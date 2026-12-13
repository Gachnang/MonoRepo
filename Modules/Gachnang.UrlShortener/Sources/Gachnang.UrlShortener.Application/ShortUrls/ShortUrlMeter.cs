using System.Diagnostics.Metrics;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines the meter for short URLs.</summary>
internal sealed class ShortUrlMeter : IDisposable
{
    private const string MeterPrefix = "Gachnang.UrlShortener.ShortUrls";
    private readonly Counter<int> _createCounter;
    private readonly Counter<int> _deleteCounter;
    private readonly Counter<int> _getByShortenedUrlCounter;
    private readonly Meter _meter;
    private readonly Counter<int> _updateCounter;

    public ShortUrlMeter()
    {
        _meter = new(nameof(Gachnang));

        _createCounter = _meter.CreateCounter<int>(MeterPrefix + ".Create");
        _createCounter.Add(0);

        _updateCounter = _meter.CreateCounter<int>(MeterPrefix + ".Update");
        _updateCounter.Add(0);

        _deleteCounter = _meter.CreateCounter<int>(MeterPrefix + ".Delete");
        _deleteCounter.Add(0);

        _getByShortenedUrlCounter = _meter.CreateCounter<int>(MeterPrefix + ".GetByShortenedUrl");
        _getByShortenedUrlCounter.Add(0);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _meter.Dispose();
    }

    /// <summary>Records the creation of a short URL by incrementing a counter.</summary>
    /// <param name="shortenUrl">Adds a tag containing <see cref="IShortUrlFull.ShortenedUrl" /> to the metric.</param>
    /// <param name="count">Specifies the number of short URLs created in a single call, default is one.</param>
    public void RecordShortUrlCreated(string? shortenUrl = null, int count = 1)
    {
        if (shortenUrl is not null)
        {
            _createCounter.Add(
                count,
                new KeyValuePair<string, object?>(nameof(IShortUrlFull.ShortenedUrl), shortenUrl));
        }
        else
        {
            _createCounter.Add(count);
        }
    }

    /// <summary>Records an update for a short URL by incrementing a counter. The default increment value is one.</summary>
    /// <param name="shortenUrl">Adds a tag containing <see cref="IShortUrlFull.ShortenedUrl" /> to the metric.</param>
    /// <param name="count">Specifies the number of updates to add to the counter.</param>
    public void RecordShortUrlUpdated(string? shortenUrl = null, int count = 1)
    {
        if (shortenUrl is not null)
        {
            _updateCounter.Add(
                count,
                new KeyValuePair<string, object?>(nameof(IShortUrlFull.ShortenedUrl), shortenUrl));
        }
        else
        {
            _updateCounter.Add(count);
        }
    }

    /// <summary>
    ///     Records the deletion of a short URL by incrementing a counter. The counter tracks how many deletions have
    ///     occurred.
    /// </summary>
    /// <param name="shortenUrl">Adds a tag containing <see cref="IShortUrlFull.ShortenedUrl" /> to the metric.</param>
    /// <param name="count">Specifies the number of deletions to add to the counter.</param>
    public void RecordShortUrlDeleted(string? shortenUrl = null, int count = 1)
    {
        if (shortenUrl is not null)
        {
            _deleteCounter.Add(
                count,
                new KeyValuePair<string, object?>(nameof(IShortUrlFull.ShortenedUrl), shortenUrl));
        }
        else
        {
            _deleteCounter.Add(count);
        }
    }

    /// <summary>Records the number of times a shortened URL is accessed by its <see cref="IShortUrlFull.ShortenedUrl" />.</summary>
    /// <param name="shortenUrl">Adds a tag containing <see cref="IShortUrlFull.ShortenedUrl" /> to the metric.</param>
    /// <param name="count">Specifies how many times to increment the access count.</param>
    public void RecordShortUrlGetByShortenedUrl(string? shortenUrl = null, int count = 1)
    {
        if (shortenUrl is not null)
        {
            _getByShortenedUrlCounter.Add(
                count,
                new KeyValuePair<string, object?>(nameof(IShortUrlFull.ShortenedUrl), shortenUrl));
        }
        else
        {
            _getByShortenedUrlCounter.Add(count);
        }
    }
}
