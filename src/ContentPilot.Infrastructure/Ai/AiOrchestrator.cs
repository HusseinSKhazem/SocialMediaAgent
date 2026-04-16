using System.Text.Json.Nodes;
using ContentPilot.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Infrastructure.Ai;

internal sealed class AiOrchestrator(
    [FromKeyedServices(AiKeys.Primary)] IAiProvider primary,
    [FromKeyedServices(AiKeys.Fallback)] IAiProvider fallback,
    ILogger<AiOrchestrator> log) : IAiOrchestrator
{
    public async Task<AiResult<T>> GenerateStructuredAsync<T>(
        string system,
        string user,
        JsonObject jsonSchema,
        AiCallOptions? options = null,
        CancellationToken ct = default)
    {
        try
        {
            return await primary.GenerateStructuredAsync<T>(system, user, jsonSchema, options, ct);
        }
        catch (AiTransientException ex)
        {
            log.LogWarning(ex, "Primary AI provider {Primary} failed transiently, trying fallback {Fallback}",
                primary.Name, fallback.Name);
            return await fallback.GenerateStructuredAsync<T>(system, user, jsonSchema, options, ct);
        }
        catch (AiSchemaViolationException ex)
        {
            log.LogWarning(ex, "Primary AI provider {Primary} kept violating schema, trying fallback {Fallback}",
                primary.Name, fallback.Name);
            return await fallback.GenerateStructuredAsync<T>(system, user, jsonSchema, options, ct);
        }
    }
}

internal static class AiKeys
{
    public const string Primary = "ai.primary";
    public const string Fallback = "ai.fallback";
}
