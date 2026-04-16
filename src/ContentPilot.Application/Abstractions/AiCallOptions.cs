namespace ContentPilot.Application.Abstractions;

public sealed record AiCallOptions(
    int MaxTokens = 4096,
    double Temperature = 0.4,
    int MaxRetriesOnSchemaViolation = 2,
    string? Model = null);
