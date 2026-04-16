namespace ContentPilot.Infrastructure.Ai;

public sealed class AiSchemaViolationException(string provider, string body, Exception? inner = null)
    : Exception($"{provider} returned content that did not match the requested schema.", inner)
{
    public string Provider { get; } = provider;
    public string Body { get; } = body;
}

public sealed class AiTransientException(string provider, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public string Provider { get; } = provider;
}
