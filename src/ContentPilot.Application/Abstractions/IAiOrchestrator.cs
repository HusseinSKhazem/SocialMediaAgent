using System.Text.Json.Nodes;

namespace ContentPilot.Application.Abstractions;

public interface IAiOrchestrator
{
    Task<AiResult<T>> GenerateStructuredAsync<T>(
        string system,
        string user,
        JsonObject jsonSchema,
        AiCallOptions? options = null,
        CancellationToken ct = default);
}
