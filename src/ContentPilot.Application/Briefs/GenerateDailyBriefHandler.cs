using System.Text.Json;
using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Domain.Briefs;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace ContentPilot.Application.Briefs;

public sealed class GenerateDailyBriefHandler(
    IUserProfileRepository profiles,
    ISocialAccountRepository accounts,
    IAccountMetricSnapshotRepository accountMetrics,
    IPostRepository posts,
    ICompetitorRepository competitors,
    ICompetitorPostRepository competitorPosts,
    IDailyBriefRepository briefs,
    IAiOrchestrator ai,
    IClock clock,
    DailyBriefPromptBuilder promptBuilder,
    DailyBriefDtoValidator validator,
    IUnitOfWork uow,
    ILogger<GenerateDailyBriefHandler> log)
{
    public async Task<DailyBrief> HandleAsync(string userId, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var profile = await profiles.GetByUserIdAsync(userId, ct);
        var tz = ResolveTimezone(profile?.Timezone);
        var todayLocal = clock.TodayInZone(tz);

        var existing = await briefs.GetForDateAsync(userId, todayLocal, ct);

        var ctx = new BriefContext(
            UserId: userId,
            TodayLocal: todayLocal,
            Timezone: tz.Id,
            Profile: profile,
            Accounts: await accounts.ListForUserAsync(userId, ct),
            AccountMetrics: await accountMetrics.ListLatestForUserAsync(userId, Domain.Analytics.MetricsWindow.Last30Days, ct),
            RecentPosts: await posts.ListRecentForUserAsync(userId, days: 30, ct),
            Competitors: await competitors.ListForUserAsync(userId, ct),
            CompetitorPosts: await competitorPosts.ListTopForUserAsync(userId, days: 7, take: 20, ct),
            RecentBriefs: await briefs.ListRecentAsync(userId, take: 7, ct));

        var system = promptBuilder.BuildSystem();
        var user = promptBuilder.BuildUser(ctx);
        var schema = DailyBriefSchema.Build();

        log.LogInformation("Generating daily brief for {UserId} on {Date}", userId, todayLocal);

        var aiResult = await ai.GenerateStructuredAsync<DailyBriefDto>(system, user, schema, options: null, ct);
        await validator.ValidateAndThrowAsync(aiResult.Value, ct);

        var verdict = Enum.Parse<Verdict>(aiResult.Value.Verdict);
        var payloadJson = JsonSerializer.SerializeToDocument(aiResult.Value);

        if (existing is null)
        {
            var brief = new DailyBrief(userId, todayLocal, verdict, payloadJson, aiResult.ModelName);
            await briefs.AddAsync(brief, ct);
            await uow.SaveChangesAsync(ct);
            log.LogInformation("Daily brief saved (new) for {UserId} model={Model} latency={LatencyMs}ms",
                userId, aiResult.ModelName, aiResult.Latency.TotalMilliseconds);
            return brief;
        }

        existing.Replace(verdict, payloadJson, aiResult.ModelName);
        await uow.SaveChangesAsync(ct);
        log.LogInformation("Daily brief replaced for {UserId} model={Model}", userId, aiResult.ModelName);
        return existing;
    }

    private static TimeZoneInfo ResolveTimezone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return TimeZoneInfo.Utc;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch { return TimeZoneInfo.Utc; }
    }
}
