using System.Text;
using System.Text.Json;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using ContentPilot.Domain.Users;

namespace ContentPilot.Application.Briefs;

public sealed class DailyBriefPromptBuilder
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public string BuildSystem() => """
        You are ContentPilot, a strategic content advisor for a single creator.
        You analyse one creator's recent performance, their tracked competitors,
        and the last week of briefs they followed or ignored. You produce ONE
        Daily Brief covering today.

        Hard rules:
        - Output STRICT JSON matching the schema. No markdown, no commentary.
        - "verdict" is one of Post, Rest, DoublePost, RepostWinner.
        - Choose Rest only when data clearly suggests over-posting fatigue or zero
          inventory. Prefer Post by default unless the data argues otherwise.
        - When verdict is Post|DoublePost|RepostWinner, content_brief MUST be present.
        - The hook is the first line of the post. Make it sharp, specific, and unique
          to the creator's voice. Avoid generic engagement-bait.
        - The caption is finished copy the user could publish as-is. Match their
          stated tone and the words/phrases they're known for. Honor the "avoid" list.
        - Hashtags: 5..15 platform-appropriate tags. No #fyp/#viral spam.
        - suggested_post_at_utc must be inside today (in the user's timezone) and
          aligned to one of the engagement windows when available.
        - Competitor signals: 3..5 if data is available, otherwise fewer. Each must
          tie back to specifics from the supplied competitor posts.
        - weekly_outlook must contain exactly 7 entries starting today, one per day.
        """;

    public string BuildUser(BriefContext ctx)
    {
        var sb = new StringBuilder(8192);
        sb.AppendLine("CONTEXT (compact JSON):");

        var payload = new
        {
            today_local = ctx.TodayLocal.ToString("yyyy-MM-dd"),
            timezone = ctx.Timezone,
            user = new
            {
                niche = ctx.Profile?.Niche,
                voice = ctx.Profile?.Voice,
                goals = ctx.Profile?.Goals.Select(g => g.ToString()).ToArray() ?? []
            },
            connected_accounts = ctx.Accounts.Select(a => new
            {
                platform = a.Platform.ToString(),
                handle = a.Handle,
                status = a.Status.ToString()
            }).ToArray(),
            account_metrics_30d = ctx.AccountMetrics
                .Where(m => m.Window == MetricsWindow.Last30Days)
                .Select(m => new
                {
                    social_account_id = m.SocialAccountId,
                    captured_at = m.CapturedAt,
                    followers = m.Followers,
                    reach = m.Reach,
                    impressions = m.Impressions,
                    engagement_rate = Math.Round(m.EngagementRate, 4)
                }).ToArray(),
            recent_posts = ctx.RecentPosts.Take(20).Select(p => new
            {
                platform_post_id = p.PlatformPostId,
                format = p.Format.ToString(),
                published_at = p.PublishedAt,
                content_excerpt = Truncate(p.ContentText, 240),
                metrics = JsonElementOrEmpty(p.Metrics)
            }).ToArray(),
            top_competitor_posts = ctx.CompetitorPosts.Take(20).Select(c => new
            {
                competitor_id = c.CompetitorId,
                platform_post_id = c.PlatformPostId,
                format = c.Format.ToString(),
                published_at = c.PublishedAt,
                engagement_velocity = Math.Round(c.EngagementVelocity, 3),
                content_excerpt = Truncate(c.ContentText, 240),
                permalink = c.PermalinkUrl,
                metrics = JsonElementOrEmpty(c.Metrics)
            }).ToArray(),
            tracked_competitor_handles = ctx.Competitors.Select(c => new
            {
                platform = c.Platform.ToString(),
                handle = c.Handle
            }).ToArray(),
            recent_briefs_feedback = ctx.RecentBriefs.Take(7).Select(b => new
            {
                date = b.BriefDate.ToString("yyyy-MM-dd"),
                verdict = b.Verdict.ToString(),
                feedback = b.Feedback.ToString()
            }).ToArray()
        };

        sb.AppendLine(JsonSerializer.Serialize(payload, JsonOpts));
        sb.AppendLine();
        sb.AppendLine("Produce today's Daily Brief now as JSON only.");
        return sb.ToString();
    }

    private static string Truncate(string s, int n) =>
        string.IsNullOrEmpty(s) ? "" : (s.Length <= n ? s : s[..n] + "...");

    private static object? JsonElementOrEmpty(JsonDocument? doc) =>
        doc is null ? null : (object)doc.RootElement.Clone();
}

public sealed record BriefContext(
    string UserId,
    DateOnly TodayLocal,
    string Timezone,
    UserProfile? Profile,
    IReadOnlyList<SocialAccount> Accounts,
    IReadOnlyList<AccountMetricSnapshot> AccountMetrics,
    IReadOnlyList<Post> RecentPosts,
    IReadOnlyList<Competitor> Competitors,
    IReadOnlyList<CompetitorPost> CompetitorPosts,
    IReadOnlyList<DailyBrief> RecentBriefs);
