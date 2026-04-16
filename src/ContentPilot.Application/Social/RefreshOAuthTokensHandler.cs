using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Application.Social;

public sealed class RefreshOAuthTokensHandler(
    ISocialAccountRepository accounts,
    IPlatformAdapterFactory adapters,
    IClock clock,
    IUnitOfWork uow,
    ILogger<RefreshOAuthTokensHandler> log)
{
    public async Task HandleAsync(CancellationToken ct)
    {
        var horizon = clock.UtcNow.AddHours(2);
        var due = await accounts.ListExpiringAsync(horizon, ct);

        foreach (var account in due)
        {
            try
            {
                var adapter = adapters.For(account.Platform);
                var refreshed = await adapter.RefreshTokenAsync(account, ct);
                account.RefreshToken(refreshed);
                log.LogInformation("Refreshed token for {Platform}:{Handle}", account.Platform, account.Handle);
            }
            catch (PlatformAuthExpiredException ex)
            {
                account.MarkNeedsReauth(ex.Message);
                log.LogWarning(ex, "Token refresh failed (needs reauth) {Platform}:{Handle}", account.Platform, account.Handle);
            }
            catch (PlatformAdapterException ex)
            {
                account.MarkError(ex.Message);
                log.LogWarning(ex, "Token refresh adapter error {Platform}:{Handle}", account.Platform, account.Handle);
            }
        }

        await uow.SaveChangesAsync(ct);
    }
}
