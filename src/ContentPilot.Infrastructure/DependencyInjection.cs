using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Abstractions;
using ContentPilot.Infrastructure.Ai;
using ContentPilot.Infrastructure.Crypto;
using ContentPilot.Infrastructure.Http;
using ContentPilot.Infrastructure.Jobs;
using ContentPilot.Infrastructure.Persistence;
using ContentPilot.Infrastructure.Social;
using ContentPilot.Infrastructure.Social.Instagram;
using ContentPilot.Infrastructure.Social.LinkedIn;
using ContentPilot.Infrastructure.Social.TikTok;
using ContentPilot.Infrastructure.Social.XPlatform;
using ContentPilot.Infrastructure.Social.YouTube;
using ContentPilot.Infrastructure.Time;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace ContentPilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddSingleton<IClock, SystemClock>();

        AddPersistence(services, cfg);
        AddCrypto(services, cfg);
        AddAi(services, cfg);
        AddHangfire(services, cfg);
        AddSocial(services, cfg);

        services.AddScoped<RecurringJobsRegistrar>();

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration cfg)
    {
        var conn = cfg.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

        services.AddDbContext<AppDbContext>(opts =>
        {
            opts.UseNpgsql(conn, npg => npg.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<ISocialAccountRepository, SocialAccountRepository>();
        services.AddScoped<IAccountMetricSnapshotRepository, AccountMetricSnapshotRepository>();
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<ICompetitorRepository, CompetitorRepository>();
        services.AddScoped<ICompetitorPostRepository, CompetitorPostRepository>();
        services.AddScoped<IDailyBriefRepository, DailyBriefRepository>();
        services.AddScoped<IScheduledPostRepository, ScheduledPostRepository>();
    }

    private static void AddCrypto(IServiceCollection services, IConfiguration cfg)
    {
        services.Configure<TokenProtectorOptions>(cfg.GetSection(TokenProtectorOptions.SectionName));
        services.AddSingleton<ITokenProtector, AesGcmTokenProtector>();
    }

    private static void AddAi(IServiceCollection services, IConfiguration cfg)
    {
        services.Configure<ClaudeOptions>(cfg.GetSection(ClaudeOptions.SectionName));
        services.Configure<OpenAiOptions>(cfg.GetSection(OpenAiOptions.SectionName));
        services.Configure<AiOrchestratorOptions>(cfg.GetSection(AiOrchestratorOptions.SectionName));

        services.AddHttpClient("anthropic", (sp, c) =>
        {
            var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ClaudeOptions>>().Value;
            c.BaseAddress = new Uri(o.BaseUrl);
            c.Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds);
        }).AddPolicyHandler(PolicyRegistry.StandardRetry());

        services.AddHttpClient("openai", (sp, c) =>
        {
            var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenAiOptions>>().Value;
            c.BaseAddress = new Uri(o.BaseUrl);
            c.Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds);
        }).AddPolicyHandler(PolicyRegistry.StandardRetry());

        services.AddKeyedScoped<IAiProvider>(AiKeys.Primary, (sp, _) =>
            ActivatorUtilities.CreateInstance<ClaudeAiProvider>(sp,
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("anthropic")));

        services.AddKeyedScoped<IAiProvider>(AiKeys.Fallback, (sp, _) =>
            ActivatorUtilities.CreateInstance<OpenAiProvider>(sp,
                sp.GetRequiredService<IHttpClientFactory>().CreateClient("openai")));

        services.AddScoped<IAiOrchestrator, AiOrchestrator>();
    }

    private static void AddHangfire(IServiceCollection services, IConfiguration cfg)
    {
        var conn = cfg.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

        services.AddHangfire(c =>
        {
            c.UseSimpleAssemblyNameTypeSerializer();
            c.UseRecommendedSerializerSettings();
            c.UsePostgreSqlStorage(p => p.UseNpgsqlConnection(conn));
        });

        services.AddHangfireServer(opts =>
        {
            opts.WorkerCount = Environment.ProcessorCount * 2;
            opts.Queues = new[] { "default", "ai", "social" };
        });

        services.AddScoped<SyncAccountMetricsJob>();
        services.AddScoped<ScanCompetitorsJob>();
        services.AddScoped<GenerateDailyBriefJob>();
        services.AddScoped<RefreshOAuthTokensJob>();
        services.AddScoped<PublishScheduledPostJob>();
    }

    private static void AddSocial(IServiceCollection services, IConfiguration cfg)
    {
        services.Configure<InstagramOptions>(cfg.GetSection(InstagramOptions.SectionName));
        services.Configure<TikTokOptions>(cfg.GetSection(TikTokOptions.SectionName));
        services.Configure<YouTubeOptions>(cfg.GetSection(YouTubeOptions.SectionName));
        services.Configure<XOptions>(cfg.GetSection(XOptions.SectionName));
        services.Configure<LinkedInOptions>(cfg.GetSection(LinkedInOptions.SectionName));

        var refitSettings = new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer(new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))
        };

        services.AddRefitClient<IInstagramGraphApi>(refitSettings)
            .ConfigureHttpClient((sp, c) =>
            {
                var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<InstagramOptions>>().Value;
                c.BaseAddress = new Uri($"{o.GraphBaseUrl.TrimEnd('/')}/{o.GraphApiVersion}/");
                c.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddPolicyHandler(PolicyRegistry.StandardRetry())
            .AddPolicyHandler(PolicyRegistry.StandardCircuitBreaker());

        services.AddHttpClient<InstagramOAuth>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<TikTokOAuth>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<YouTubeOAuth>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<XOAuth>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<LinkedInOAuth>(c => c.Timeout = TimeSpan.FromSeconds(30));

        services.AddScoped<InstagramAdapter>();
        services.AddScoped<TikTokAdapter>();
        services.AddScoped<YouTubeAdapter>();
        services.AddScoped<XAdapter>();
        services.AddScoped<LinkedInAdapter>();

        services.AddScoped<IPlatformAdapterFactory, PlatformAdapterFactory>();
    }

}
