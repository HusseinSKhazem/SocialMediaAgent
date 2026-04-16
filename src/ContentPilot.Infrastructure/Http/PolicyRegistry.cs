using System.Net;
using Polly;
using Polly.Extensions.Http;

namespace ContentPilot.Infrastructure.Http;

internal static class PolicyRegistry
{
    public static IAsyncPolicy<HttpResponseMessage> StandardRetry() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: (retry, response, _) =>
                {
                    var ra = response?.Result?.Headers.RetryAfter?.Delta;
                    if (ra.HasValue) return ra.Value;
                    return TimeSpan.FromSeconds(Math.Pow(2, retry));
                },
                onRetryAsync: (_, _, _, _) => Task.CompletedTask);

    public static IAsyncPolicy<HttpResponseMessage> StandardCircuitBreaker() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(handledEventsAllowedBeforeBreaking: 5, durationOfBreak: TimeSpan.FromSeconds(30));
}
