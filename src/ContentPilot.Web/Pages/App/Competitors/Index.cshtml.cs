using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Social;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContentPilot.Web.Pages.App.Competitors;

public sealed class IndexModel(
    ICompetitorRepository competitors,
    IUnitOfWork uow) : PageModel
{
    public IReadOnlyList<Competitor> Competitors { get; private set; } = Array.Empty<Competitor>();

    [BindProperty] public InputModel Input { get; set; } = new();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Competitors = await competitors.ListForUserAsync(userId, ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid) { await OnGetAsync(ct); return Page(); }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var competitor = new Competitor(userId, Input.Platform, Input.Handle.Trim().TrimStart('@'), platformUserId: null, note: Input.Note);
        await competitors.AddAsync(competitor, ct);
        await uow.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public sealed class InputModel
    {
        [Required] public Platform Platform { get; set; } = Platform.Instagram;
        [Required, StringLength(80)] public string Handle { get; set; } = "";
        [StringLength(280)] public string? Note { get; set; }
    }
}
