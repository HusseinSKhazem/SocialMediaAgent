using ContentPilot.Infrastructure.Jobs;

namespace ContentPilot.Web.Api;

internal static class CronEndpoints
{
    public static IEndpointRouteBuilder MapCronEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/cron");

        g.MapPost("/refresh-tokens", async (HttpContext ctx, IConfiguration cfg, RefreshOAuthTokensJob job, CancellationToken ct) =>
        {
            if (!IsAuthorised(ctx, cfg)) return Results.Unauthorized();
            await job.RunAsync(Guid.NewGuid().ToString(), ct);
            return Results.Ok(new { ok = true });
        });

        return app;
    }

    private static bool IsAuthorised(HttpContext ctx, IConfiguration cfg)
    {
        var expected = cfg["Cron:TriggerToken"];
        if (string.IsNullOrWhiteSpace(expected)) return false;
        var provided = ctx.Request.Headers["X-Cron-Token"].ToString();
        return CryptographicEquals(expected, provided);
    }

    private static bool CryptographicEquals(string a, string b)
    {
        if (a.Length != b.Length) return false;
        var diff = 0;
        for (var i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
