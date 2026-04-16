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

internal sealed class OpenAiProvider(
    HttpClient http,
    IOptions<OpenAiOptions> opts,
    ILogger<OpenAiProvider> log) : IAiProvider
{
    public string Name => "openai";

    private readonly OpenAiOptions _opts = opts.Value;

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
            throw new InvalidOperationException("OpenAI API key is not configured (Ai:OpenAi:ApiKey).");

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
                temperature = opt.Temperature,
                max_tokens = opt.MaxTokens,
                response_format = new
                {
                    type = "json_schema",
                    json_schema = new
                    {
                        name = "DailyBrief",
                        strict = true,
                        schema = jsonSchema
                    }
                },
                messages = new object[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = attempt == 0 ? user : user + "\n\nSchema validation failed; re-emit JSON exactly matching the schema." }
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
            {
                Content = JsonContent.Create(body, options: JsonOpts)
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opts.ApiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage resp;
            try
            {
                resp = await http.SendAsync(req, ct);
            }
            catch (HttpRequestException ex)
            {
                throw new AiTransientException(Name, "OpenAI transport failure", ex);
            }

            var raw = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                if (resp.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout
                    || (int)resp.StatusCode >= 500)
                {
                    throw new AiTransientException(Name, $"OpenAI returned {(int)resp.StatusCode}: {Trim(raw)}");
                }
                throw new InvalidOperationException($"OpenAI call failed ({(int)resp.StatusCode}): {Trim(raw)}");
            }

            try
            {
                using var doc = JsonDocument.Parse(raw);
                var (json, inputTokens, outputTokens) = ExtractMessage(doc.RootElement);
                if (json is null)
                    throw new AiSchemaViolationException(Name, raw);

                var value = JsonSerializer.Deserialize<T>(json.Value.GetRawText(), JsonOpts)
                    ?? throw new AiSchemaViolationException(Name, raw);
                sw.Stop();
                return new AiResult<T>(value, Name, model, inputTokens, outputTokens, sw.Elapsed);
            }
            catch (AiSchemaViolationException) when (attempt < maxRetries)
            {
                log.LogWarning("OpenAI returned non-schema content (attempt {Attempt}); retrying", attempt + 1);
                lastError = new AiSchemaViolationException(Name, raw);
                continue;
            }
            catch (JsonException ex) when (attempt < maxRetries)
            {
                log.LogWarning(ex, "OpenAI returned invalid JSON (attempt {Attempt}); retrying", attempt + 1);
                lastError = new AiSchemaViolationException(Name, raw, ex);
                continue;
            }
        }

        throw lastError ?? new AiSchemaViolationException(Name, "");
    }

    private static (JsonElement? json, int inputTokens, int outputTokens) ExtractMessage(JsonElement root)
    {
        var inputTokens = 0;
        var outputTokens = 0;
        if (root.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("prompt_tokens", out var pt)) inputTokens = pt.GetInt32();
            if (usage.TryGetProperty("completion_tokens", out var ct)) outputTokens = ct.GetInt32();
        }

        if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array)
            return (null, inputTokens, outputTokens);

        foreach (var choice in choices.EnumerateArray())
        {
            if (!choice.TryGetProperty("message", out var msg)) continue;
            if (!msg.TryGetProperty("content", out var content)) continue;
            var text = content.GetString();
            if (string.IsNullOrWhiteSpace(text)) continue;
            try
            {
                using var inner = JsonDocument.Parse(text);
                return (inner.RootElement.Clone(), inputTokens, outputTokens);
            }
            catch (JsonException)
            {
                return (null, inputTokens, outputTokens);
            }
        }
        return (null, inputTokens, outputTokens);
    }

    private static string Trim(string s) => s.Length <= 500 ? s : s[..500] + "...";
}
