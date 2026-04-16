namespace ContentPilot.Domain.Content;

public readonly record struct Hashtag
{
    public string Value { get; }

    public Hashtag(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var trimmed = value.Trim().TrimStart('#');
        if (trimmed.Length == 0 || trimmed.Length > 100)
            throw new ArgumentException("Hashtag must be 1..100 chars after trimming.", nameof(value));
        Value = trimmed;
    }

    public override string ToString() => "#" + Value;
}
