using MelodyMap.Core;

namespace MelodyMap.Web.Services;

public enum PreviewLookupStatus
{
    Found,
    NotFound,
    Failed,
    TemporarilyUnavailable
}

/// <summary>
/// Represents the outcome of looking up a song preview from cache or iTunes.
/// </summary>
public class PreviewLookupResult
{
    public PreviewLookupStatus Status { get; init; }

    public PreviewInfo? Preview { get; init; }

    public static PreviewLookupResult Found(PreviewInfo preview) => new()
    {
        Status = PreviewLookupStatus.Found,
        Preview = preview
    };

    public static PreviewLookupResult NotFound() => new()
    {
        Status = PreviewLookupStatus.NotFound
    };

    public static PreviewLookupResult Failed() => new()
    {
        Status = PreviewLookupStatus.Failed
    };

    public static PreviewLookupResult TemporarilyUnavailable() => new()
    {
        Status = PreviewLookupStatus.TemporarilyUnavailable
    };
}
