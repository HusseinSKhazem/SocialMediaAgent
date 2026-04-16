using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Application.Social;

public sealed class PublishScheduledPostHandler(
    IScheduledPostRepository scheduled,
    ISocialAccountRepository accounts,
    IPlatformAdapterFactory adapters,
    IClock clock,
    IUnitOfWork uow,
    ILogger<PublishScheduledPostHandler> log)
{
    public async Task HandleAsync(Guid scheduledPostId, CancellationToken ct)
    {
        var sp = await scheduled.GetAsync(scheduledPostId, ct)
            ?? throw new InvalidOperationException($"ScheduledPost {scheduledPostId} not found");
        if (sp.Status is Domain.Content.ScheduledPostStatus.Published or Domain.Content.ScheduledPostStatus.Cancelled)
            return;

        var account = await accounts.GetAsync(sp.SocialAccountId, ct)
            ?? throw new InvalidOperationException("Account not found");

        var adapter = adapters.For(account.Platform);
        sp.MarkPublishing();
        await uow.SaveChangesAsync(ct);

        try
        {
            var payload = JsonSerializer.Deserialize<OutgoingPost>(sp.Payload.RootElement.GetRawText())
                ?? throw new InvalidOperationException("Payload deserialization failed");
            var result = await adapter.PublishPostAsync(account, payload, ct);
            sp.MarkPublished(result.PlatformPostId, clock.UtcNow);
            await uow.SaveChangesAsync(ct);
            log.LogInformation("Published scheduled post {Id} -> {PlatformPostId}", sp.Id, result.PlatformPostId);
        }
        catch (PlatformAdapterException ex)
        {
            sp.MarkFailed(ex.Message);
            await uow.SaveChangesAsync(ct);
            log.LogError(ex, "Failed to publish scheduled post {Id}", sp.Id);
            throw;
        }
    }
}
