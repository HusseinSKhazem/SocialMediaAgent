using ContentPilot.Domain.Social;

namespace ContentPilot.Application.Abstractions;

public interface IPlatformAdapterFactory
{
    ISocialPlatformAdapter For(Platform platform);
}
