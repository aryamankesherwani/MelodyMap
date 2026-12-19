using MelodyMap.Core;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Services;

/// <summary>
/// Stores processed playlist results in memory for 30 minutes under a random GUID key.
/// </summary>
public static class PlaylistCache
{
    public static readonly TimeSpan Expiration = TimeSpan.FromMinutes(30);

    public static Guid Save(IMemoryCache cache, PlaylistResult result)
    {
        var id = Guid.NewGuid();
        cache.Set(
            BuildKey(id),
            result,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = Expiration,
                // Every result counts as 1 unit toward the 200-entry SizeLimit configured in Program.cs.
                Size = 1
            });
        return id;
    }

    public static bool TryGet(IMemoryCache cache, string? rawId, out PlaylistResult? result)
    {
        result = null;

        if (!Guid.TryParse(rawId, out var id))
        {
            return false;
        }

        return cache.TryGetValue(BuildKey(id), out result) && result is not null;
    }

    private static string BuildKey(Guid id) => $"playlist:{id:D}";
}
