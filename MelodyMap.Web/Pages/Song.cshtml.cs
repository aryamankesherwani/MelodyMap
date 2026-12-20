using MelodyMap.Core;
using MelodyMap.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class SongModel : PageModel
{
    private readonly IMemoryCache _cache;
    private readonly PreviewService _previewService;

    public SongModel(IMemoryCache cache, PreviewService previewService)
    {
        _cache = cache;
        _previewService = previewService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Title { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Artist { get; set; }

    public bool IsExpiredOrMissing { get; private set; }

    public Song? MatchedSong { get; private set; }

    public PreviewLookupResult PreviewResult { get; private set; } = PreviewLookupResult.NotFound();

    public string? SpotifySearchUrl { get; private set; }

    public async Task OnGetAsync()
    {
        if (!PlaylistCache.TryGet(_cache, Id, out var cached) || cached is null)
        {
            IsExpiredOrMissing = true;
            return;
        }

        // Only call iTunes for a song that actually exists in this cached playlist.
        var match = FindSong(cached.Songs, Title, Artist);
        if (match is null)
        {
            return;
        }

        MatchedSong = match;
        SpotifySearchUrl = SpotifyLink.BuildSearchUrl(match.Title, match.Artist);
        PreviewResult = await _previewService.GetPreviewAsync(
            match.Title,
            match.Artist,
            HttpContext.RequestAborted);
    }

    private static Song? FindSong(IEnumerable<Song> songs, string? title, string? artist)
    {
        var targetTitle = NormalizeText(title);
        var targetArtist = NormalizeText(artist);

        if (targetTitle.Length == 0 || targetArtist.Length == 0)
        {
            return null;
        }

        return songs.FirstOrDefault(song =>
            song is not null
            && string.Equals(NormalizeText(song.Title), targetTitle, StringComparison.OrdinalIgnoreCase)
            && string.Equals(NormalizeText(song.Artist), targetArtist, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
