using System.Security.Cryptography;
using System.Text;

namespace ContentPilot.Web.Api;

internal static class WebhookEndpoints
{
    public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/webhooks");

        g.MapGet("/instagram", (HttpRequest req, IConfiguration cfg) =>
        {
            var verifyToken = cfg["Social:Instagram:WebhookVerifyToken"];
            var mode = req.Query["hub.mode"].ToString();
            var token = req.Query["hub.verify_token"].ToString();
            var challenge = req.Query["hub.challenge"].ToString();
            if (mode == "subscribe" && !string.IsNullOrEmpty(verifyToken) && token == verifyToken)
                return Results.Text(challenge, "text/plain");
            return Results.Forbid();
        });

        g.MapPost("/instagram", async (HttpContext ctx, IConfiguration cfg, ILoggerFactory lf) =>
        {
            var log = lf.CreateLogger("InstagramWebhook");
            using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            var signature = ctx.Request.Headers["X-Hub-Signature-256"].ToString();
            var secret = cfg["Social:Instagram:AppSecret"];

            if (string.IsNullOrEmpty(secret) || !VerifySignature(body, signature, secret))
            {
                log.LogWarning("Instagram webhook signature failed");
                return Results.Unauthorized();
            }

            log.LogInformation("Instagram webhook received bytes={Len}", body.Length);
            return Results.Ok();
        }).DisableAntiforgery();

        return app;
    }

    private static bool VerifySignature(string body, string headerValue, string secret)
    {
        if (!headerValue.StartsWith("sha256=", StringComparison.Ordinal)) return false;
        var sigHex = headerValue["sha256=".Length..];
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(body);
        var hash = HMACSHA256.HashData(key, data);
        var expected = Convert.ToHexString(hash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(sigHex.ToLowerInvariant()));
    }
}
