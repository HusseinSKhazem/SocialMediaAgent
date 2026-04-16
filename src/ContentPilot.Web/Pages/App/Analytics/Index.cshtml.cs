using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Social;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Analytics;

public sealed class IndexModel(
    ISocialAccountRepository accounts,
    IAccountMetricSnapshotRepository snapshots) : PageModel
{
    public IReadOnlyList<SocialAccount> Accounts { get; private set; } = Array.Empty<SocialAccount>();
    public IReadOnlyList<AccountMetricSnapshot> Snapshots { get; private set; } = Array.Empty<AccountMetricSnapshot>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Accounts = await accounts.ListForUserAsync(userId, ct);
        Snapshots = await snapshots.ListLatestForUserAsync(userId, MetricsWindow.Last30Days, ct);
    }

    public SocialAccount? AccountFor(Guid id) => Accounts.FirstOrDefault(a => a.Id == id);
}
