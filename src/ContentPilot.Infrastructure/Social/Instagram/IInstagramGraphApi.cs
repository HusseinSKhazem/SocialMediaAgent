using System.Text.Json.Serialization;
using Refit;

namespace ContentPilot.Infrastructure.Social.Instagram;

public interface IInstagramGraphApi
{
    [Get("/me")]
    Task<InstagramUserDto> GetMeAsync(
        [AliasAs("fields")] string fields,
        [AliasAs("access_token")] string accessToken,
        CancellationToken ct);

    [Get("/{userId}/insights")]
    Task<InstagramInsightsEnvelope> GetUserInsightsAsync(
        string userId,
        [AliasAs("metric")] string metric,
        [AliasAs("period")] string period,
        [AliasAs("metric_type")] string? metricType,
        [AliasAs("access_token")] string accessToken,
        CancellationToken ct);

    [Get("/{userId}/media")]
    Task<InstagramMediaPage> GetUserMediaAsync(
        string userId,
        [AliasAs("fields")] string fields,
        [AliasAs("limit")] int limit,
        [AliasAs("access_token")] string accessToken,
        CancellationToken ct);

    [Get("/{mediaId}/insights")]
    Task<InstagramInsightsEnvelope> GetMediaInsightsAsync(
        string mediaId,
        [AliasAs("metric")] string metric,
        [AliasAs("access_token")] string accessToken,
        CancellationToken ct);

    [Post("/{userId}/media")]
    Task<InstagramContainerCreated> CreateMediaContainerAsync(
        string userId,
        [Body(BodySerializationMethod.UrlEncoded)] IDictionary<string, string> form,
        CancellationToken ct);

    [Post("/{userId}/media_publish")]
    Task<InstagramPublished> PublishMediaAsync(
        string userId,
        [AliasAs("creation_id")] string creationId,
        [AliasAs("access_token")] string accessToken,
        CancellationToken ct);
}

public sealed record InstagramUserDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("username")] string? Username,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("profile_picture_url")] string? ProfilePictureUrl,
    [property: JsonPropertyName("account_type")] string? AccountType,
    [property: JsonPropertyName("followers_count")] long? FollowersCount,
    [property: JsonPropertyName("follows_count")] long? FollowsCount,
    [property: JsonPropertyName("media_count")] long? MediaCount);

public sealed record InstagramInsightsEnvelope(
    [property: JsonPropertyName("data")] List<InstagramInsightDto> Data);

public sealed record InstagramInsightDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("period")] string Period,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("values")] List<InstagramInsightValueDto> Values);

public sealed record InstagramInsightValueDto(
    [property: JsonPropertyName("value")] System.Text.Json.JsonElement Value,
    [property: JsonPropertyName("end_time")] DateTimeOffset? EndTime);

public sealed record InstagramMediaPage(
    [property: JsonPropertyName("data")] List<InstagramMediaDto> Data,
    [property: JsonPropertyName("paging")] InstagramPaging? Paging);

public sealed record InstagramPaging(
    [property: JsonPropertyName("cursors")] InstagramCursors? Cursors,
    [property: JsonPropertyName("next")] string? Next);

public sealed record InstagramCursors(
    [property: JsonPropertyName("before")] string? Before,
    [property: JsonPropertyName("after")] string? After);

public sealed record InstagramMediaDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("caption")] string? Caption,
    [property: JsonPropertyName("media_type")] string? MediaType,
    [property: JsonPropertyName("media_product_type")] string? MediaProductType,
    [property: JsonPropertyName("media_url")] string? MediaUrl,
    [property: JsonPropertyName("permalink")] string? Permalink,
    [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl,
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("like_count")] long? LikeCount,
    [property: JsonPropertyName("comments_count")] long? CommentsCount);

public sealed record InstagramContainerCreated(
    [property: JsonPropertyName("id")] string Id);

public sealed record InstagramPublished(
    [property: JsonPropertyName("id")] string Id);
