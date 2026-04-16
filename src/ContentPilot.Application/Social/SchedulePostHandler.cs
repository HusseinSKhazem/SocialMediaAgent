using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Social.Models;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;

namespace ContentPilot.Application.Social;

public sealed record SchedulePostCommand(
    string UserId,
    Guid SocialAccountId,
    DateTimeOffset ScheduledForUtc,
    Format Format,
    string Caption,
    IReadOnlyList<string> Hashtags,
    IReadOnlyList<string> MediaUrls,
    string? FirstComment);

public sealed class SchedulePostHandler(
    ISocialAccountRepository accounts,
    IScheduledPostRepository scheduled,
    IClock clock,
    IUnitOfWork uow)
{
    public async Task<ScheduledPost> HandleAsync(SchedulePostCommand cmd, CancellationToken ct)
    {
        var account = await accounts.GetAsync(cmd.SocialAccountId, ct)
            ?? throw new InvalidOperationException("Social account not found.");
        if (account.UserId != cmd.UserId)
            throw new UnauthorizedAccessException("Account does not belong to user.");
        if (cmd.ScheduledForUtc <= clock.UtcNow)
            throw new InvalidOperationException("Scheduled time must be in the future.");

        var outgoing = new OutgoingPost(
            account.Platform,
            cmd.Format,
            cmd.Caption,
            cmd.Hashtags,
            cmd.MediaUrls,
            cmd.FirstComment);

        var payload = JsonSerializer.SerializeToDocument(outgoing);
        var post = new ScheduledPost(cmd.UserId, account.Id, cmd.ScheduledForUtc, payload);
        await scheduled.AddAsync(post, ct);
        await uow.SaveChangesAsync(ct);
        return post;
    }
}
