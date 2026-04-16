using System.Security.Claims;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Social;
using ContentPilot.Infrastructure.Jobs;
using ContentPilot.Infrastructure.Social.Instagram;
using ContentPilot.Infrastructure.Social.LinkedIn;
using ContentPilot.Infrastructure.Social.TikTok;
using ContentPilot.Infrastructure.Social.XPlatform;
using ContentPilot.Infrastructure.Social.YouTube;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace ContentPilot.Web.Api;

internal static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/oauth").RequireAuthorization();

        g.MapPost("/instagram/start", StartInstagramAsync).DisableAntiforgery();
        g.MapGet("/instagram/callback", InstagramCallbackAsync);

        g.MapPost("/tiktok/start", (HttpContext ctx, TikTokOAuth oauth, OAuthStateStore states) =>
        {
            var state = states.Issue(ctx.User.RequireUserId(), Platform.TikTok);
            return Results.Redirect(oauth.BuildAuthorizeUrl(state));
        }).DisableAntiforgery();

        g.MapPost("/youtube/start", (HttpContext ctx, YouTubeOAuth oauth, OAuthStateStore states) =>
        {
            var state = states.Issue(ctx.User.RequireUserId(), Platform.YouTube);
            return Results.Redirect(oauth.BuildAuthorizeUrl(state));
        }).DisableAntiforgery();

        g.MapPost("/x/start", (HttpContext ctx, XOAuth oauth, OAuthStateStore states) =>
        {
            var (url, verifier) = oauth.BuildAuthorizeUrl(states.IssueWithExtra(ctx.User.RequireUserId(), Platform.X, out var stateKey));
            states.SetExtra(stateKey, verifier);
            return Results.Redirect(url);
        }).DisableAntiforgery();

        g.MapPost("/linkedin/start", (HttpContext ctx, LinkedInOAuth oauth, OAuthStateStore states) =>
        {
            var state = states.Issue(ctx.User.RequireUserId(), Platform.LinkedIn);
            return Results.Redirect(oauth.BuildAuthorizeUrl(state));
        }).DisableAntiforgery();

        g.MapGet("/{platform}/callback",
            (string platform) => Results.Problem($"Callback for {platform} not yet implemented in this scaffold."));

        return app;
    }

    private static IResult StartInstagramAsync(
        HttpContext ctx,
        InstagramOAuth oauth,
        OAuthStateStore states)
    {
        var userId = ctx.User.RequireUserId();
        var state = states.Issue(userId, Platform.Instagram);
        return Results.Redirect(oauth.BuildAuthorizeUrl(state));
    }

    private static async Task<IResult> InstagramCallbackAsync(
        [FromQuery] string code,
        [FromQuery] string state,
        InstagramOAuth oauth,
        ITokenProtector tokens,
        ISocialAccountRepository accounts,
        IUnitOfWork uow,
        OAuthStateStore states,
        RecurringJobsRegistrar jobs,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
            return Results.BadRequest("Missing code or state.");

        if (!states.TryConsume(state, out var record) || record.Platform != Platform.Instagram)
            return Results.BadRequest("State expired or unknown.");

        var shortLived = await oauth.ExchangeCodeAsync(code, ct);
        var longLived = await oauth.ExchangeToLongLivedAsync(shortLived.AccessToken, ct);

        var existing = await accounts.FindByPlatformUserAsync(record.UserId, Platform.Instagram, shortLived.UserId.ToString(), ct);
        var token = new OAuthToken(
            AccessTokenCipher: tokens.Encrypt(longLived.AccessToken),
            RefreshTokenCipher: null,
            ExpiresAt: DateTimeOffset.UtcNow.AddSeconds(longLived.ExpiresIn),
            KeyId: tokens.ActiveKeyId,
            Scopes: shortLived.Permissions ?? "");

        if (existing is not null)
        {
            existing.RefreshToken(token);
        }
        else
        {
            var account = new SocialAccount(
                userId: record.UserId,
                platform: Platform.Instagram,
                platformUserId: shortLived.UserId.ToString(),
                handle: $"ig_user_{shortLived.UserId}",
                token: token);
            await accounts.AddAsync(account, ct);
        }

        await uow.SaveChangesAsync(ct);

        var saved = existing ?? await accounts.FindByPlatformUserAsync(record.UserId, Platform.Instagram, shortLived.UserId.ToString(), ct);
        if (saved is not null)
            jobs.EnqueueSyncNow(saved.Id);

        return Results.Redirect("/app/accounts?connected=instagram");
    }

    public static string RequireUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Missing user id claim.");
}

public sealed class OAuthStateStore
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    private readonly Dictionary<string, OAuthStateRecord> _store = new();
    private readonly Dictionary<string, string> _extras = new();
    private readonly object _gate = new();

    public string Issue(string userId, Platform platform)
    {
        var state = Guid.NewGuid().ToString("N");
        lock (_gate) _store[state] = new OAuthStateRecord(userId, platform, DateTimeOffset.UtcNow + Ttl);
        return state;
    }

    public string IssueWithExtra(string userId, Platform platform, out string state)
    {
        state = Guid.NewGuid().ToString("N");
        lock (_gate) _store[state] = new OAuthStateRecord(userId, platform, DateTimeOffset.UtcNow + Ttl);
        return state;
    }

    public void SetExtra(string state, string value)
    {
        lock (_gate) _extras[state] = value;
    }

    public bool TryConsume(string state, out OAuthStateRecord record)
    {
        lock (_gate)
        {
            if (_store.TryGetValue(state, out var r) && r.ExpiresAt > DateTimeOffset.UtcNow)
            {
                _store.Remove(state);
                record = r;
                return true;
            }
            record = default;
            return false;
        }
    }

    public string? PopExtra(string state)
    {
        lock (_gate)
        {
            return _extras.Remove(state, out var v) ? v : null;
        }
    }
}

public readonly record struct OAuthStateRecord(string UserId, Platform Platform, DateTimeOffset ExpiresAt);
