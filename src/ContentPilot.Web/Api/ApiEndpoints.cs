namespace ContentPilot.Web.Api;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        api.MapOAuthEndpoints();
        api.MapBriefEndpoints();
        api.MapCronEndpoints();
        api.MapWebhookEndpoints();
        return app;
    }
}
