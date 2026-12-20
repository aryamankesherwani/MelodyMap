using System.Text.Json;
using MelodyMap.Core;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Web.Services;

/// <summary>
/// Looks up 30-second song previews from the iTunes Search API with caching and an outgoing request limit.
/// </summary>
public class PreviewService
{
    public const string HttpClientName = "ItunesPreview";
    public const int MaxResponseBytes = 256 * 1024;
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan FoundCacheDuration = TimeSpan.FromHours(24);
    public static readonly TimeSpan NotFoundCacheDuration = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan FailureCacheDuration = TimeSpan.FromMinutes(1);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly OutgoingRateLimiter _rateLimiter;

    public PreviewService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        OutgoingRateLimiter rateLimiter)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _rateLimiter = rateLimiter;
    }

    public async Task<PreviewLookupResult> GetPreviewAsync(
        string? title,
        string? artist,
        CancellationToken cancellationToken = default)
    {
        var normalizedTitle = NormalizeText(title);
        var normalizedArtist = NormalizeText(artist);

        if (normalizedTitle.Length == 0 || normalizedArtist.Length == 0)
        {
            return PreviewLookupResult.NotFound();
        }

        // Check the cache before the rate limiter so cached results never count against the limit.
        var cacheKey = BuildCacheKey(normalizedTitle, normalizedArtist);
        if (_cache.TryGetValue(cacheKey, out PreviewLookupResult? cached) && cached is not null)
        {
            return cached;
        }

        var searchUrl = BuildSearchUrl(normalizedTitle, normalizedArtist, includeIndiaCountry: false);
        var firstAttempt = await FetchAndMatchAsync(searchUrl, normalizedTitle, normalizedArtist, cancellationToken);

        if (firstAttempt.Status == PreviewLookupStatus.TemporarilyUnavailable)
        {
            // Do not cache rate-limit responses so requests work again once the minute resets.
            return firstAttempt;
        }

        if (firstAttempt.Status == PreviewLookupStatus.Found)
        {
            CacheResult(cacheKey, firstAttempt, FoundCacheDuration);
            return firstAttempt;
        }

        if (firstAttempt.Status == PreviewLookupStatus.Failed)
        {
            CacheResult(cacheKey, firstAttempt, FailureCacheDuration);
            return firstAttempt;
        }

        // Valid JSON returned no match in the default store; retry once with the India storefront.
        var indiaSearchUrl = BuildSearchUrl(normalizedTitle, normalizedArtist, includeIndiaCountry: true);
        var retryAttempt = await FetchAndMatchAsync(indiaSearchUrl, normalizedTitle, normalizedArtist, cancellationToken);

        if (retryAttempt.Status == PreviewLookupStatus.TemporarilyUnavailable)
        {
            return retryAttempt;
        }

        if (retryAttempt.Status == PreviewLookupStatus.Found)
        {
            CacheResult(cacheKey, retryAttempt, FoundCacheDuration);
            return retryAttempt;
        }

        if (retryAttempt.Status == PreviewLookupStatus.Failed)
        {
            CacheResult(cacheKey, retryAttempt, FailureCacheDuration);
            return retryAttempt;
        }

        CacheResult(cacheKey, retryAttempt, NotFoundCacheDuration);
        return retryAttempt;
    }

    private async Task<PreviewLookupResult> FetchAndMatchAsync(
        string url,
        string title,
        string artist,
        CancellationToken cancellationToken)
    {
        // If the visitor already left, stop before using a rate-limiter slot or calling iTunes.
        cancellationToken.ThrowIfCancellationRequested();

        if (!_rateLimiter.TryAcquire())
        {
            return PreviewLookupResult.TemporarilyUnavailable();
        }

        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return PreviewLookupResult.Failed();
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!IsValidJson(json))
            {
                return PreviewLookupResult.Failed();
            }

            var match = PreviewMatcher.ChooseMatch(title, artist, json);
            return match is not null
                ? PreviewLookupResult.Found(match)
                : PreviewLookupResult.NotFound();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The visitor left; let cancellation propagate so nothing is cached as a failure.
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException
            or OperationCanceledException
            or InvalidOperationException)
        {
            // Never throw to the page on timeout, network error, redirect refusal, or oversized response.
            return PreviewLookupResult.Failed();
        }
    }

    private void CacheResult(string key, PreviewLookupResult result, TimeSpan duration)
    {
        _cache.Set(
            key,
            result,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = duration,
                // Every preview entry counts as 1 unit toward the shared IMemoryCache SizeLimit.
                Size = 1
            });
    }

    private static string BuildSearchUrl(string title, string artist, bool includeIndiaCountry)
    {
        var term = Uri.EscapeDataString($"{title} {artist}");
        var url = $"https://itunes.apple.com/search?term={term}&entity=song&limit=15";
        return includeIndiaCountry ? $"{url}&country=IN" : url;
    }

    private static bool IsValidJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var _ = JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string BuildCacheKey(string normalizedTitle, string normalizedArtist)
    {
        // Use a null separator and lowercasing so case/space differences share one cache entry.
        return $"preview:{normalizedTitle.ToLowerInvariant()}\0{normalizedArtist.ToLowerInvariant()}";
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
