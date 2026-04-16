namespace ContentPilot.Domain.Content;

public sealed record Hook(string Text)
{
    public static Hook From(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        var t = text.Trim();
        if (t.Length > 280) t = t[..280];
        return new Hook(t);
    }
}
