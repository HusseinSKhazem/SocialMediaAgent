namespace ContentPilot.Domain.Users;

public sealed record VoiceProfile(
    string Tone,
    IReadOnlyList<string> Adjectives,
    IReadOnlyList<string> Avoid,
    string? SignaturePhrasing,
    string? AudienceDescription)
{
    public static VoiceProfile Empty { get; } = new(
        Tone: "neutral",
        Adjectives: Array.Empty<string>(),
        Avoid: Array.Empty<string>(),
        SignaturePhrasing: null,
        AudienceDescription: null);
}
