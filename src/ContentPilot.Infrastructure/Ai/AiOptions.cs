namespace ContentPilot.Infrastructure.Ai;

public sealed class ClaudeOptions
{
    public const string SectionName = "Ai:Claude";
    public string ApiKey { get; set; } = "";
    public string BaseUrl { get; set; } = "https://api.anthropic.com";
    public string Model { get; set; } = "claude-sonnet-4-5";
    public string AnthropicVersion { get; set; } = "2023-06-01";
    public int TimeoutSeconds { get; set; } = 90;
}

public sealed class OpenAiOptions
{
    public const string SectionName = "Ai:OpenAi";
    public string ApiKey { get; set; } = "";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o";
    public int TimeoutSeconds { get; set; } = 90;
}

public sealed class AiOrchestratorOptions
{
    public const string SectionName = "Ai";
    public int MaxFallbackRetries { get; set; } = 2;
}
