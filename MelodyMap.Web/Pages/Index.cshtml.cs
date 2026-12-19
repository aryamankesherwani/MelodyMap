using System.Text;
using MelodyMap.Core;
using MelodyMap.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Pages;

// Cap total request size at 2 MB to reject oversized uploads before the 1 MB CSV check runs
// and prevent unnecessary memory or bandwidth use. Razor Pages applies this attribute at the page level.
[RequestSizeLimit(2 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 2 * 1024 * 1024)]
public class IndexModel : PageModel
{
    public const int MaxPastedCharacters = 10_000;
    public const long MaxCsvBytes = 1024 * 1024; // 1 MB

    private readonly DatasetStore _datasetStore;
    private readonly IMemoryCache _cache;

    public IndexModel(DatasetStore datasetStore, IMemoryCache cache)
    {
        _datasetStore = datasetStore;
        _cache = cache;
    }

    [BindProperty]
    public string? PastedText { get; set; }

    [BindProperty]
    public IFormFile? CsvFile { get; set; }

    public string? ErrorMessage { get; set; }

    public string? DatasetMessage => _datasetStore.LoadMessage;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        PlaylistResult result;

        if (CsvFile is not null)
        {
            var extension = Path.GetExtension(CsvFile.FileName);
            if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
            {
                ErrorMessage = "Only .csv files are accepted.";
                return Page();
            }

            if (CsvFile.Length == 0)
            {
                ErrorMessage = "The uploaded CSV file is empty.";
                return Page();
            }

            if (CsvFile.Length > MaxCsvBytes)
            {
                ErrorMessage = "The CSV file must be 1 MB or smaller.";
                return Page();
            }

            // Read the upload straight into memory as UTF-8 so we never write user files to disk.
            string csvText;
            using (var stream = CsvFile.OpenReadStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            {
                csvText = await reader.ReadToEndAsync();
            }

            result = PlaylistProcessor.FromCsvText(csvText, _datasetStore.Songs);
        }
        else
        {
            if (PastedText is not null && PastedText.Length > MaxPastedCharacters)
            {
                ErrorMessage = $"Pasted text must be {MaxPastedCharacters:N0} characters or fewer.";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(PastedText))
            {
                ErrorMessage = "Paste a list of songs, upload a .csv file, or click \"Try a sample playlist\".";
                return Page();
            }

            result = PlaylistProcessor.FromPastedText(PastedText, _datasetStore.Songs);
        }

        var id = PlaylistCache.Save(_cache, result);
        return RedirectToPage("/Results", new { id });
    }

    public IActionResult OnPostSample()
    {
        var result = PlaylistProcessor.FromPastedText(SampleData.PastedPlaylist, _datasetStore.Songs);
        var id = PlaylistCache.Save(_cache, result);
        return RedirectToPage("/Results", new { id });
    }
}
