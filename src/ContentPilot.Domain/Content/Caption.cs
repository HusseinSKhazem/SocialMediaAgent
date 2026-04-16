namespace ContentPilot.Domain.Content;

public sealed record Caption(string Text)
{
    public static Caption From(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new Caption(text.Trim());
    }
}
