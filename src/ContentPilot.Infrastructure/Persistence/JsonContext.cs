using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ContentPilot.Infrastructure.Persistence;

internal static class JsonContext
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
    };

    public static ValueComparer<List<T>> ListComparer<T>() => new(
        (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
        v => v == null ? 0 : v.Aggregate(0, (h, x) => HashCode.Combine(h, x == null ? 0 : x.GetHashCode())),
        v => v == null ? new List<T>() : v.ToList());

    public static ValueComparer<IReadOnlyList<T>> ReadOnlyListComparer<T>() => new(
        (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
        v => v == null ? 0 : v.Aggregate(0, (h, x) => HashCode.Combine(h, x == null ? 0 : x.GetHashCode())),
        v => v == null ? (IReadOnlyList<T>)Array.Empty<T>() : v.ToArray());
}
