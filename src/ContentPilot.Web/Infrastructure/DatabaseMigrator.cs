using ContentPilot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContentPilot.Web.Infrastructure;

internal static class DatabaseMigrator
{
    public static async Task RunAsync(IServiceProvider services, IWebHostEnvironment env)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigrator");
        try
        {
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pending.Count > 0)
            {
                log.LogInformation("Applying {Count} pending migrations", pending.Count);
                await db.Database.MigrateAsync();
            }
        }
        catch (Exception ex) when (env.IsDevelopment())
        {
            log.LogWarning(ex, "Database not reachable in development; skipping auto-migrate.");
        }
    }
}
