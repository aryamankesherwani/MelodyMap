using System.Net;
using MelodyMap.Web.Services;
using Microsoft.Extensions.Caching.Memory;

namespace MelodyMap.Tests;

public class PreviewServiceTests
{
    private const string FoundTereNaamJson = """
        {
          "resultCount": 1,
          "results": [
            {
              "artistName": "Udit Narayan & Alka Yagnik",
              "trackName": "Tere Naam",
              "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a",
              "artworkUrl100": "https://is1-ssl.mzstatic.com/art.jpg",
              "trackViewUrl": "https://music.apple.com/in/album/tere-naam/123"
            }
          ]
        }
        """;

    private const string EmptyResultsJson = """{"resultCount":0,"results":[]}""";

    [Fact]
    public async Task GetPreviewAsync_FoundOnFirstCall_ReturnsMatchAndCallsExpectedUrl()
    {
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(FoundTereNaamJson)));
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        var result = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");

        Assert.Equal(PreviewLookupStatus.Found, result.Status);
        Assert.NotNull(result.Preview);
        Assert.Equal("https://audio-ssl.itunes.apple.com/preview.m4a", result.Preview.PreviewUrl);
        Assert.Equal("https://is1-ssl.mzstatic.com/art.jpg", result.Preview.ArtworkUrl);
        Assert.Single(handler.RequestedUrls);
        Assert.Equal(
            "https://itunes.apple.com/search?term=Tere%20Naam%20Udit%20Narayan&entity=song&limit=15",
            handler.RequestedUrls[0]);
    }

    [Fact]
    public async Task GetPreviewAsync_NotFoundFirstCallFoundOnIndiaRetry_ReturnsMatch()
    {
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            var url = request.RequestUri?.AbsoluteUri ?? "";
            var json = url.Contains("country=IN", StringComparison.Ordinal)
                ? FoundTereNaamJson
                : EmptyResultsJson;
            return Task.FromResult(JsonResponse(json));
        });
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        var result = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");

        Assert.Equal(PreviewLookupStatus.Found, result.Status);
        Assert.NotNull(result.Preview);
        Assert.Equal(2, handler.RequestedUrls.Count);
        Assert.DoesNotContain("country=IN", handler.RequestedUrls[0], StringComparison.Ordinal);
        Assert.EndsWith("&country=IN", handler.RequestedUrls[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetPreviewAsync_Timeout_ReturnsFailedWithoutThrowing()
    {
        var handler = new FakeHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("Simulated timeout"));
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        var result = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");

        Assert.Equal(PreviewLookupStatus.Failed, result.Status);
        Assert.Null(result.Preview);
        Assert.Single(handler.RequestedUrls);
    }

    [Fact]
    public async Task GetPreviewAsync_SecondRequestForSameSong_UsesCacheAndMakesNoHttpCall()
    {
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(FoundTereNaamJson)));
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        var first = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        var second = await service.GetPreviewAsync("  tere   naam ", "udit   narayan");

        Assert.Equal(PreviewLookupStatus.Found, first.Status);
        Assert.Equal(PreviewLookupStatus.Found, second.Status);
        Assert.Equal(first.Preview?.PreviewUrl, second.Preview?.PreviewUrl);
        Assert.Single(handler.RequestedUrls);
    }

    [Fact]
    public async Task GetPreviewAsync_OutgoingLimitReached_ReturnsTemporarilyUnavailableAndStillServesCache()
    {
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            if (request.RequestUri?.Query.Contains("Tere%20Naam", StringComparison.Ordinal) == true)
            {
                return Task.FromResult(JsonResponse(FoundTereNaamJson));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        });
        using var cache = CreateCache();
        var limiter = new OutgoingRateLimiter(maxRequests: 15, window: TimeSpan.FromMinutes(1));
        var service = CreateService(handler, cache, limiter);

        // Cache one song up front using the first of the 15 allowed calls.
        var cachedSeed = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        Assert.Equal(PreviewLookupStatus.Found, cachedSeed.Status);

        // Use the remaining 14 allowed calls on distinct songs.
        for (var i = 1; i <= 14; i++)
        {
            var result = await service.GetPreviewAsync("Song", $"Artist {i}");
            Assert.Equal(PreviewLookupStatus.Failed, result.Status);
        }

        Assert.Equal(15, handler.RequestedUrls.Count);

        // The 16th uncached request must be blocked without making an HTTP call.
        var blocked = await service.GetPreviewAsync("Another Song", "Another Artist");
        Assert.Equal(PreviewLookupStatus.TemporarilyUnavailable, blocked.Status);
        Assert.Null(blocked.Preview);
        Assert.Equal(15, handler.RequestedUrls.Count);

        // Cached results still succeed and do not count toward the limit.
        var fromCache = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        Assert.Equal(PreviewLookupStatus.Found, fromCache.Status);
        Assert.Equal(15, handler.RequestedUrls.Count);
    }

    [Fact]
    public async Task GetPreviewAsync_CallerCancelledDuringRequest_DoesNotCacheAndLaterCallRequestsAgain()
    {
        using var cts = new CancellationTokenSource();
        var attempt = 0;
        var handler = new FakeHttpMessageHandler((_, token) =>
        {
            attempt++;
            if (attempt == 1)
            {
                cts.Cancel();
                throw new TaskCanceledException("Visitor left", null, token);
            }

            return Task.FromResult(JsonResponse(FoundTereNaamJson));
        });
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetPreviewAsync("Tere Naam", "Udit Narayan", cts.Token));
        Assert.Single(handler.RequestedUrls);

        var later = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        Assert.Equal(PreviewLookupStatus.Found, later.Status);
        Assert.NotNull(later.Preview);
        Assert.Equal(2, handler.RequestedUrls.Count);
    }

    [Fact]
    public async Task GetPreviewAsync_CallerAlreadyCancelled_DoesNotCacheOrUseLimiterSlot()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(FoundTereNaamJson)));
        using var cache = CreateCache();
        var limiter = new OutgoingRateLimiter(maxRequests: 1, window: TimeSpan.FromMinutes(1));
        var service = CreateService(handler, cache, limiter);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetPreviewAsync("Tere Naam", "Udit Narayan", cts.Token));
        Assert.Empty(handler.RequestedUrls);

        var later = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        Assert.Equal(PreviewLookupStatus.Found, later.Status);
        Assert.Single(handler.RequestedUrls);
    }

    [Fact]
    public async Task GetPreviewAsync_TimeoutWithoutCancellation_CachesFailedResult()
    {
        var handler = new FakeHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("Simulated timeout"));
        using var cache = CreateCache();
        var service = CreateService(handler, cache, new OutgoingRateLimiter());

        var first = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");
        var second = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");

        Assert.Equal(PreviewLookupStatus.Failed, first.Status);
        Assert.Equal(PreviewLookupStatus.Failed, second.Status);
        Assert.Single(handler.RequestedUrls);
    }

    [Fact]
    public async Task GetPreviewAsync_IndiaRetry_UsesTwoLimiterSlots()
    {
        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            var url = request.RequestUri?.AbsoluteUri ?? "";
            var json = url.Contains("country=IN", StringComparison.Ordinal)
                ? FoundTereNaamJson
                : EmptyResultsJson;
            return Task.FromResult(JsonResponse(json));
        });
        using var cache = CreateCache();
        var limiter = new OutgoingRateLimiter(maxRequests: 2, window: TimeSpan.FromMinutes(1));
        var service = CreateService(handler, cache, limiter);

        var result = await service.GetPreviewAsync("Tere Naam", "Udit Narayan");

        Assert.Equal(PreviewLookupStatus.Found, result.Status);
        Assert.Equal(2, handler.RequestedUrls.Count);

        var next = await service.GetPreviewAsync("Another Song", "Another Artist");
        Assert.Equal(PreviewLookupStatus.TemporarilyUnavailable, next.Status);
        Assert.Equal(2, handler.RequestedUrls.Count);
    }

    private static IMemoryCache CreateCache()
    {
        return new MemoryCache(new MemoryCacheOptions { SizeLimit = 500 });
    }

    private static PreviewService CreateService(
        HttpMessageHandler handler,
        IMemoryCache cache,
        OutgoingRateLimiter limiter)
    {
        var factory = new FakeHttpClientFactory(handler);
        return new PreviewService(factory, cache, limiter);
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        };
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public FakeHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name)
        {
            return new HttpClient(_handler, disposeHandler: false)
            {
                Timeout = PreviewService.RequestTimeout,
                MaxResponseContentBufferSize = PreviewService.MaxResponseBytes
            };
        }
    }

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public FakeHttpMessageHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }

        public List<string> RequestedUrls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestedUrls.Add(request.RequestUri?.AbsoluteUri ?? "");
            return _responder(request, cancellationToken);
        }
    }
}
