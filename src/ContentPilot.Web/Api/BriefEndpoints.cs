using ContentPilot.Application.Abstractions;
using ContentPilot.Application.Briefs;
using ContentPilot.Domain.Briefs;
using ContentPilot.Infrastructure.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace ContentPilot.Web.Api;

internal static class BriefEndpoints
{
    public static IEndpointRouteBuilder MapBriefEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/brief").RequireAuthorization().RequireRateLimiting("ai-per-user");

        g.MapPost("/regenerate", async (HttpContext ctx, RecurringJobsRegistrar jobs) =>
        {
            var userId = ctx.User.RequireUserId();
            var jobId = jobs.EnqueueBriefNow(userId);
            return Results.Accepted($"/api/brief/status/{jobId}", new { jobId });
        });

        g.MapPost("/feedback", async (
            [FromBody] BriefFeedbackRequest req,
            HttpContext ctx,
            IDailyBriefRepository briefs,
            IUnitOfWork uow,
            CancellationToken ct) =>
        {
            var userId = ctx.User.RequireUserId();
            var brief = await briefs.GetForDateAsync(userId, req.Date, ct);
            if (brief is null) return Results.NotFound();
            if (!Enum.TryParse<BriefFeedback>(req.Feedback, ignoreCase: true, out var fb))
                return Results.BadRequest("Unknown feedback value.");
            brief.Record(fb, req.Note, DateTimeOffset.UtcNow);
            await uow.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record BriefFeedbackRequest(DateOnly Date, string Feedback, string? Note);
