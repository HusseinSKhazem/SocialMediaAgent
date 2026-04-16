using ContentPilot.Domain.Common;

namespace ContentPilot.Domain.Users;

public sealed class UserProfile : Entity
{
    private UserProfile() { }

    public UserProfile(string userId, string? niche, string ianaTimezone)
    {
        UserId = userId;
        Niche = niche;
        Timezone = ianaTimezone;
        Voice = VoiceProfile.Empty;
        Goals = Array.Empty<Goal>();
    }

    public string UserId { get; private set; } = default!;
    public string? Niche { get; private set; }
    public string Timezone { get; private set; } = "UTC";
    public VoiceProfile Voice { get; private set; } = VoiceProfile.Empty;
    public IReadOnlyList<Goal> Goals { get; private set; } = Array.Empty<Goal>();

    public void UpdateNiche(string? niche) => Niche = niche;
    public void UpdateTimezone(string ianaTimezone) => Timezone = ianaTimezone;
    public void UpdateVoice(VoiceProfile voice) => Voice = voice;
    public void UpdateGoals(IEnumerable<Goal> goals) => Goals = goals.Distinct().ToArray();
}
