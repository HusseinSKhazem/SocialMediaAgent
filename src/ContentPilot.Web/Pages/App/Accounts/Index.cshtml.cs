using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Social;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Accounts;

public sealed class IndexModel(ISocialAccountRepository accounts) : PageModel
{
    public IReadOnlyList<SocialAccount> Connected { get; private set; } = Array.Empty<SocialAccount>();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Connected = await accounts.ListForUserAsync(userId, ct);
    }
}
