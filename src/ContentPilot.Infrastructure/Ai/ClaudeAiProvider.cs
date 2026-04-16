using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using ContentPilot.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ContentPilot.Infrastructure.Ai;

internal sealed class ClaudeAiProvider(
    HttpClient http,
    IOptions<ClaudeOptions> opts,
    ILogger<ClaudeAiProvider> log) : IAiProvider
{
    public string Name => "anthropic";

    private readonly ClaudeOptions _opts = opts.Value;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<AiResult<T>> GenerateStructuredAsync<T>(
        string system,
        string user,
        JsonObject jsonSchema,
        AiCallOptions? options = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opts.ApiKey))
            throw new InvalidOperationException("Anthropic API key is not configured (Ai:Claude:ApiKey).");

        var opt = options ?? new AiCallOptions();
        var model = opt.Model ?? _opts.Model;
        var maxRetries = Math.Max(0, opt.MaxRetriesOnSchemaViolation);

        Exception? lastError = null;
        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            var sw = Stopwatch.StartNew();

            var body = new
            {
                model,
                max_tokens = opt.MaxTokens,
                temperature = opt.Temperature,
                system,
                tools = new object[]
                {
                    new
                    {
                        name = "emit_brief",
                        description = "Emit the structured Daily Brief.",
                        input_schema = jsonSchema
                    }
                },
                tool_choice = new { type = "tool", name = "emit_brief" },
                messages = new object[]
                {
                    new { role = "user", content = attempt == 0 ? user : user + "\n\nSchema validation failed on the previous attempt. Re-emit the JSON exactly matching the tool input_schema."
                    }
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
            {
                Content = JsonContent.Create(body, options: JsonOpts)
            };
            req.Headers.Add("x-api-key", _opts.ApiKey);
            req.Headers.Add("anthropic-version", _opts.AnthropicVersion);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage resp;
            try
            {
                resp = await http.SendAsync(req, ct);
            }
            catch (HttpRequestException ex)
            {
                throw new AiTransientException(Name, "Anthropic transport failure", ex);
            }

            var raw = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                if (resp.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout
                    || (int)resp.StatusCode >= 500)
                {
                    throw new AiTransientException(Name, $"Anthropic returned {(int)resp.StatusCode}: {Trim(raw)}");
                }
                throw new InvalidOperationException($"Anthropic call failed ({(int)resp.StatusCode}): {Trim(raw)}");
            }

            try
            {
                using var doc = JsonDocument.Parse(raw);
                var (toolJson, inputTokens, outputTokens) = ExtractToolUse(doc.RootElement);
                if (toolJson is null)
                    throw new AiSchemaViolationException(Name, raw);

                var value = JsonSerializer.Deserialize<T>(toolJson.Value.GetRawText(), JsonOpts)
                    ?? throw new AiSchemaViolationException(Name, raw);
                sw.Stop();
                return new AiResult<T>(value, Name, model, inputTokens, outputTokens, sw.Elapsed);
            }
            catch (AiSchemaViolationException) when (attempt < maxRetries)
            {
                log.LogWarning("Claude returned non-schema content (attempt {Attempt}); retrying", attempt + 1);
                lastError = new AiSchemaViolationException(Name, raw);
                continue;
            }
            catch (JsonException ex) when (attempt < maxRetries)
            {
                log.LogWarning(ex, "Claude returned invalid JSON (attempt {Attempt}); retrying", attempt + 1);
                lastError = new AiSchemaViolationException(Name, raw, ex);
                continue;
            }
        }

        throw lastError ?? new AiSchemaViolationException(Name, "");
    }

    private static (JsonElement? json, int inputTokens, int outputTokens) ExtractToolUse(JsonElement root)
    {
        var inputTokens = 0;
        var outputTokens = 0;
        if (root.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("input_tokens", out var it)) inputTokens = it.GetInt32();
            if (usage.TryGetProperty("output_tokens", out var ot)) outputTokens = ot.GetInt32();
        }

        if (!root.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            return (null, inputTokens, outputTokens);

        foreach (var block in content.EnumerateArray())
        {
            if (block.TryGetProperty("type", out var typ) && typ.GetString() == "tool_use"
                && block.TryGetProperty("input", out var input))
            {
                return (input.Clone(), inputTokens, outputTokens);
            }
        }
        return (null, inputTokens, outputTokens);
    }

    private static string Trim(string s) => s.Length <= 500 ? s : s[..500] + "...";
}
