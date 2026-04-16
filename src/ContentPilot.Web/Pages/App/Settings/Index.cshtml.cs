using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Users;
using ContentPilot.Infrastructure.Jobs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Settings;

public sealed class IndexModel(
    IUserProfileRepository profiles,
    IUnitOfWork uow,
    RecurringJobsRegistrar jobs) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> AvailableTimezones { get; } =
        TimeZoneInfo.GetSystemTimeZones().Select(t => t.Id).OrderBy(s => s).ToArray();

    public bool Saved { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var profile = await profiles.GetByUserIdAsync(userId, ct);
        if (profile is not null)
        {
            Input.Niche = profile.Niche;
            Input.Timezone = profile.Timezone;
            Input.Tone = profile.Voice.Tone;
            Input.Adjectives = string.Join(", ", profile.Voice.Adjectives);
            Input.Avoid = string.Join(", ", profile.Voice.Avoid);
            Input.Audience = profile.Voice.AudienceDescription;
            Input.Goals = profile.Goals.ToArray();
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid) return Page();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var profile = await profiles.GetByUserIdAsync(userId, ct);
        var voice = new VoiceProfile(
            Tone: Input.Tone ?? "neutral",
            Adjectives: SplitCsv(Input.Adjectives),
            Avoid: SplitCsv(Input.Avoid),
            SignaturePhrasing: null,
            AudienceDescription: Input.Audience);

        if (profile is null)
        {
            profile = new UserProfile(userId, Input.Niche, Input.Timezone ?? "UTC");
            profile.UpdateVoice(voice);
            profile.UpdateGoals(Input.Goals);
            await profiles.AddAsync(profile, ct);
        }
        else
        {
            profile.UpdateNiche(Input.Niche);
            profile.UpdateTimezone(Input.Timezone ?? "UTC");
            profile.UpdateVoice(voice);
            profile.UpdateGoals(Input.Goals);
        }
        await uow.SaveChangesAsync(ct);

        jobs.RegisterPerUser(userId, profile.Timezone);

        Saved = true;
        return Page();
    }

    private static IReadOnlyList<string> SplitCsv(string? s) =>
        string.IsNullOrWhiteSpace(s)
            ? Array.Empty<string>()
            : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public sealed class InputModel
    {
        [StringLength(120)] public string? Niche { get; set; }
        [StringLength(64)] public string? Timezone { get; set; } = "UTC";
        [StringLength(60)] public string? Tone { get; set; }
        public string? Adjectives { get; set; }
        public string? Avoid { get; set; }
        public string? Audience { get; set; }
        public Goal[] Goals { get; set; } = Array.Empty<Goal>();
    }
}
