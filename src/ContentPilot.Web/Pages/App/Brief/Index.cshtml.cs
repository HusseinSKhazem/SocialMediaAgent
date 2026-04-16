using System.Security.Claims;
using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Briefs;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Users;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Brief;

public sealed class IndexModel(
    IDailyBriefRepository briefs,
    IUserProfileRepository profiles,
    IClock clock) : PageModel
{
    public DailyBrief? Brief { get; private set; }
    public DailyBriefDto? Payload { get; private set; }
    public DateOnly Today { get; private set; }
    public string Timezone { get; private set; } = "UTC";
    public UserProfile? Profile { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Profile = await profiles.GetByUserIdAsync(userId, ct);
        var tz = ResolveTimezone(Profile?.Timezone);
        Timezone = tz.Id;
        Today = clock.TodayInZone(tz);
        Brief = await briefs.GetForDateAsync(userId, Today, ct);
        if (Brief is not null)
        {
            try
            {
                Payload = JsonSerializer.Deserialize<DailyBriefDto>(Brief.Payload.RootElement.GetRawText());
            }
            catch (JsonException) { Payload = null; }
        }
    }

    private static TimeZoneInfo ResolveTimezone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return TimeZoneInfo.Utc;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch { return TimeZoneInfo.Utc; }
    }
}
