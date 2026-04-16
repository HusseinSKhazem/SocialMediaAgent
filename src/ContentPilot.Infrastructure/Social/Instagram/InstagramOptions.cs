namespace ContentPilot.Infrastructure.Social.Instagram;

public sealed class InstagramOptions
{
    public const string SectionName = "Social:Instagram";

    public string AppId { get; set; } = "";
    public string AppSecret { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scopes { get; set; } = "instagram_business_basic,instagram_business_manage_messages,instagram_business_content_publish,instagram_business_manage_insights";
    public string GraphBaseUrl { get; set; } = "https://graph.instagram.com";
    public string AuthBaseUrl { get; set; } = "https://www.instagram.com";
    public string GraphApiVersion { get; set; } = "v23.0";
}
