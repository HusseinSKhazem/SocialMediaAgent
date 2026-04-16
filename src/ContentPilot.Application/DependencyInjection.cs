using ContentPilot.Application.Briefs;
using ContentPilot.Application.Social;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ContentPilot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GenerateDailyBriefHandler>();
        services.AddScoped<SyncAccountMetricsHandler>();
        services.AddScoped<ScanCompetitorsHandler>();
        services.AddScoped<SchedulePostHandler>();
        services.AddScoped<PublishScheduledPostHandler>();
        services.AddScoped<RefreshOAuthTokensHandler>();

        services.AddSingleton<DailyBriefPromptBuilder>();
        services.AddValidatorsFromAssemblyContaining<DailyBriefDtoValidator>();
        return services;
    }
}
