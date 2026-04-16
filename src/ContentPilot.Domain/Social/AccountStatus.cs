namespace ContentPilot.Domain.Social;

public enum AccountStatus
{
    Active = 1,
    Expired = 2,
    Disconnected = 3,
    Error = 4,
    NeedsReauth = 5
}
