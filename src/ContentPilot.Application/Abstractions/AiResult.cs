namespace ContentPilot.Application.Abstractions;

public sealed record AiResult<T>(
    T Value,
    string ProviderName,
    string ModelName,
    int InputTokens,
    int OutputTokens,
    TimeSpan Latency);
