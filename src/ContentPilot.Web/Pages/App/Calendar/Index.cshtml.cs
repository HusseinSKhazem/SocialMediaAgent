using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Calendar;

public sealed class IndexModel(
    IDailyBriefRepository briefs,
    IScheduledPostRepository scheduled) : PageModel
{
    public IReadOnlyList<DailyBrief> RecentBriefs { get; private set; } = Array.Empty<DailyBrief>();
    public IReadOnlyList<ScheduledPost> Upcoming { get; private set; } = Array.Empty<ScheduledPost>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        RecentBriefs = await briefs.ListRecentAsync(userId, take: 14, ct);
        Upcoming = await scheduled.ListUpcomingForUserAsync(userId, ct);
    }
}
