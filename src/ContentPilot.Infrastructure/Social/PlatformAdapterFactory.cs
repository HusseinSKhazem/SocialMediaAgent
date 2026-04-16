using ContentPilot.Application.Abstractions;
using ContentPilot.Domain.Social;
using Microsoft.Extensions.DependencyInjection;

namespace ContentPilot.Infrastructure.Social;

internal sealed class PlatformAdapterFactory(IServiceProvider sp) : IPlatformAdapterFactory
{
    private readonly Dictionary<Platform, Func<ISocialPlatformAdapter>> _byPlatform = new()
    {
        [Platform.Instagram] = () => sp.GetRequiredService<Instagram.InstagramAdapter>(),
        [Platform.TikTok] = () => sp.GetRequiredService<TikTok.TikTokAdapter>(),
        [Platform.YouTube] = () => sp.GetRequiredService<YouTube.YouTubeAdapter>(),
        [Platform.X] = () => sp.GetRequiredService<XPlatform.XAdapter>(),
        [Platform.LinkedIn] = () => sp.GetRequiredService<LinkedIn.LinkedInAdapter>(),
    };

    public ISocialPlatformAdapter For(Platform platform) =>
        _byPlatform.TryGetValue(platform, out var factory)
            ? factory()
            : throw new NotSupportedException($"Platform {platform} not registered.");
}
