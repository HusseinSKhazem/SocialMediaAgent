using System.Text.Json;
using ContentPilot.Domain.Analytics;
using ContentPilot.Domain.Briefs;
using ContentPilot.Domain.Content;
using ContentPilot.Domain.Social;
using ContentPilot.Domain.Users;
using ContentPilot.Infrastructure.Identity;
using ContentPilot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile(
    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "ContentPilot.Web", "appsettings.json"),
    optional: true)
    .AddJsonFile(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "ContentPilot.Web", "appsettings.Development.json"),
        optional: true)
    .AddEnvironmentVariables(prefix: "ContentPilot_")
    .AddUserSecrets("contentpilot-web-9b7c4f2e-3d11-4a90-b21f-77d2c9ea1d10");

var conn = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres not set. Copy config from src/ContentPilot.Web/appsettings.Development.json or set ContentPilot_ConnectionStrings__Postgres.");

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(conn));
builder.Services.AddIdentityCore<AppUser>(o => o.User.RequireUniqueEmail = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddLogging(l => l.AddSimpleConsole(o => o.SingleLine = true));

var host = builder.Build();
var log = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");

await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await db.Database.MigrateAsync();

var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
var email = "demo@contentpilot.local";
var user = await users.FindByEmailAsync(email);
if (user is null)
{
    user = new AppUser
    {
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        DisplayName = "Demo Creator",
        Timezone = "America/New_York"
    };
    var result = await users.CreateAsync(user, "Demo!Password1");
    if (!result.Succeeded) throw new InvalidOperationException("Failed to create demo user: " + string.Join("; ", result.Errors.Select(e => e.Description)));
    log.LogInformation("Created demo user {Email}", email);
}

if (await db.UserProfiles.SingleOrDefaultAsync(p => p.UserId == user.Id) is null)
{
    var profile = new UserProfile(user.Id, niche: "Founder content for B2B SaaS", ianaTimezone: "America/New_York");
    profile.UpdateVoice(new VoiceProfile(
        Tone: "dry, direct, technical",
        Adjectives: new[] { "precise", "contrarian", "specific" },
        Avoid: new[] { "unleash", "leverage", "game-changer", "synergy" },
        SignaturePhrasing: null,
        AudienceDescription: "technical founders and senior engineers"));
    profile.UpdateGoals(new[] { Goal.BuildAuthority, Goal.GrowAudience });
    db.UserProfiles.Add(profile);
}

SocialAccount? account = await db.SocialAccounts.FirstOrDefaultAsync(a => a.UserId == user.Id);
if (account is null)
{
    account = new SocialAccount(
        userId: user.Id,
        platform: Platform.Instagram,
        platformUserId: "17841400000000000",
        handle: "demo_creator",
        token: new OAuthToken(
            AccessTokenCipher: "v1.stub.ZW1wdHk=",
            RefreshTokenCipher: null,
            ExpiresAt: DateTimeOffset.UtcNow.AddDays(60),
            KeyId: "stub",
            Scopes: "instagram_business_basic"));
    account.UpdateProfile("demo_creator", "Demo Creator", null);
    db.SocialAccounts.Add(account);
    await db.SaveChangesAsync();
}

if (!await db.AccountMetricSnapshots.AnyAsync(s => s.SocialAccountId == account.Id))
{
    var snap = new AccountMetricSnapshot(
        account.Id,
        MetricsWindow.Last30Days,
        DateTimeOffset.UtcNow.AddHours(-6),
        JsonDocument.Parse("{\"source\":\"seed\"}"));
    snap.SetTopline(followers: 8420, reach: 152_300, impressions: 241_800, engagementRate: 0.0381);
    db.AccountMetricSnapshots.Add(snap);
}

if (!await db.DailyBriefs.AnyAsync(b => b.UserId == user.Id))
{
    var payload = new
    {
        verdict = "Post",
        verdict_reasoning = "Your last 30 days show reels outpacing carousels 2.3x on reach, and your 18:00 ET slot converts 44% better than your 09:00 slot. Today is Tuesday which has been your strongest weekday for the last 6 weeks.",
        content_brief = new
        {
            platform = "Instagram",
            format = "Reel",
            hook = "Everyone says \"ship fast.\" Nobody talks about what that does to your oncall rotation.",
            caption = "I rewrote the same payments integration three times last quarter because \"ship fast\" beat \"design once.\"\n\nEvery shortcut compounded into a 2AM page.\n\nHere's the rule we landed on: if it touches money, money will page you. Design for the incident before you ship the feature.",
            hashtags = new[] { "startupengineering", "foundermode", "b2bsaas", "oncall", "shipit", "payments", "techdebt" },
            suggested_post_at_utc = DateTimeOffset.UtcNow.Date.AddHours(22).ToString("o"),
            thumbnail_direction = "Hand-held vertical, 3 frames: laptop in dim room, on-call phone ringing, coffee mug. Serif overlay text: \"Ship fast. Bleed faster.\"",
            reasoning = "Matches your contrarian tone, ties to the payments work you've posted about, and the late-evening slot aligns with your proven engagement window."
        },
        competitor_signals = new object[]
        {
            new { platform = "Instagram", handle = "linearapp", summary = "4-frame reel breaking down one shipped feature per day, 28% above their baseline reach.", why_it_works = "Concrete, time-boxed, reads like a dev journal — high saves-per-view.", permalink_url = (string?)null },
            new { platform = "Instagram", handle = "figma", summary = "Carousel contrasting \"the demo\" vs \"the bug that broke the demo.\" 2.1x engagement.", why_it_works = "Vulnerability + craft is converting this cycle across the design niche.", permalink_url = (string?)null }
        },
        weekly_outlook = new object[]
        {
            new { date = DateTime.UtcNow.Date.ToString("yyyy-MM-dd"), verdict = "Post", platform = (string?)"Instagram", headline = "Reel · shipping fast compounds oncall pain" },
            new { date = DateTime.UtcNow.Date.AddDays(1).ToString("yyyy-MM-dd"), verdict = "Rest", platform = (string?)null, headline = "Recovery day — low engagement window historically" },
            new { date = DateTime.UtcNow.Date.AddDays(2).ToString("yyyy-MM-dd"), verdict = "Post", platform = (string?)"Instagram", headline = "Carousel · payments incident postmortem lessons" },
            new { date = DateTime.UtcNow.Date.AddDays(3).ToString("yyyy-MM-dd"), verdict = "RepostWinner", platform = (string?)"Instagram", headline = "Repost Q3 oncall rules with new hook" },
            new { date = DateTime.UtcNow.Date.AddDays(4).ToString("yyyy-MM-dd"), verdict = "Post", platform = (string?)"Instagram", headline = "Thread-style reel · 3 hires, 3 misfires" },
            new { date = DateTime.UtcNow.Date.AddDays(5).ToString("yyyy-MM-dd"), verdict = "Rest", platform = (string?)null, headline = "Weekend low-engagement window" },
            new { date = DateTime.UtcNow.Date.AddDays(6).ToString("yyyy-MM-dd"), verdict = "DoublePost", platform = (string?)"Instagram", headline = "Mon AM + PM · launch-week kickoff" }
        }
    };

    var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    var brief = new DailyBrief(user.Id, DateOnly.FromDateTime(DateTime.UtcNow), Verdict.Post, doc, "seed-synthetic-v1");
    db.DailyBriefs.Add(brief);
}

if (!await db.Competitors.AnyAsync(c => c.UserId == user.Id))
{
    db.Competitors.Add(new Competitor(user.Id, Platform.Instagram, "linearapp", null, "product-led dev tool marketing"));
    db.Competitors.Add(new Competitor(user.Id, Platform.Instagram, "figma", null, "design/dev intersection"));
    db.Competitors.Add(new Competitor(user.Id, Platform.Instagram, "vercel", null, "developer brand voice"));
}

await db.SaveChangesAsync();
log.LogInformation("Seed complete. Sign in as {Email} (password Demo!Password1).", email);
