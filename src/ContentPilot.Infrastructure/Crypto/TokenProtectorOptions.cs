namespace ContentPilot.Infrastructure.Crypto;

public sealed class TokenProtectorOptions
{
    public const string SectionName = "TokenProtection";

    public string ActiveKeyId { get; set; } = "";
    public Dictionary<string, string> Keys { get; set; } = new();
}
