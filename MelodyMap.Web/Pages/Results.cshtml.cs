using MelodyMap.Core;
using MelodyMap.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ResultsModel : PageModel
{
    private readonly IMemoryCache _cache;

    public ResultsModel(IMemoryCache cache)
    {
        _cache = cache;
    }

    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? By { get; set; }

    public bool IsExpiredOrMissing { get; private set; }

    public bool GroupByNationality =>
        string.Equals(By, "nationality", StringComparison.OrdinalIgnoreCase);

    public PlaylistResult? Result { get; private set; }

    public IReadOnlyList<GroupSummary> Summaries { get; private set; } = [];

    public void OnGet()
    {
        if (!PlaylistCache.TryGet(_cache, Id, out var cached) || cached is null)
        {
            IsExpiredOrMissing = true;
            return;
        }

        Result = cached;
        Summaries = GroupByNationality
            ? cached.ArtistNationalitySummaries
            : cached.LanguageSummaries;
    }
}
