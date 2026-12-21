using MelodyMap.Core;
using MelodyMap.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ArtistModel : PageModel
{
    public const int MaxDisplayArtistNameLength = 100;

    private readonly IMemoryCache _cache;

    public ArtistModel(IMemoryCache cache)
    {
        _cache = cache;
    }

    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Name { get; set; }

    public bool IsExpiredOrMissing { get; private set; }

    public string DisplayArtistName { get; private set; } = "";

    public List<Song> Songs { get; private set; } = [];

    public void OnGet()
    {
        if (!PlaylistCache.TryGet(_cache, Id, out var cached) || cached is null)
        {
            IsExpiredOrMissing = true;
            return;
        }

        Songs = PlaylistProcessor.GetSongsByArtist(cached.Songs, Name);
        var artistName = Songs.Count > 0 ? Songs[0].Artist : (Name?.Trim() ?? "");
        DisplayArtistName = TruncateArtistName(artistName);
    }

    private static string TruncateArtistName(string name)
    {
        if (name.Length <= MaxDisplayArtistNameLength)
        {
            return name;
        }

        return string.Concat(name.AsSpan(0, MaxDisplayArtistNameLength - 3), "...");
    }
}
