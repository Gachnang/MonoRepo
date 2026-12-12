using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Gachnang.UrlShortener.Helpers;

namespace Gachnang.UrlShortener.ShortUrls;

internal sealed class ShortUrlService : IShortUrlServicePublic, IShortUrlServicePrivate
{
    private readonly ILogger<ShortUrlService> _logger;
    private readonly ShortUrlMeter _shortUrlMeter;
    private readonly IUrlShortenerUnitOfWork _unitOfWork;
    private readonly IValidator<ShortUrlCreateDto> _validator;

    public ShortUrlService(
        IUrlShortenerUnitOfWork unitOfWork,
        IValidator<ShortUrlCreateDto> validator,
        ShortUrlMeter shortUrlMeter,
        ILogger<ShortUrlService> logger)
    {
        _unitOfWork = unitOfWork;
        _validator = validator;
        _shortUrlMeter = shortUrlMeter;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<ShortUrlDto, Problem>> CreateAsync(
        ShortUrlCreateDto shortUrlCreateDto,
        CancellationToken cancellationToken = default)
    {
        // validate
        ValidationResult validationResult = await _validator.ValidateAsync(shortUrlCreateDto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // create
        ShortUrl shortUrl;
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            shortUrl = ShortUrlMapper.ToEntity(shortUrlCreateDto);
            shortUrl.ShortenedUrl = CreateReservedPlaceholder();
            await _unitOfWork.ShortUrls.AddAsync(shortUrl, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        // update with shortened URL
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            shortUrl.ShortenedUrl = Base62.EncodeNumberToBase62(shortUrl.Id.Value);
            await _unitOfWork.ShortUrls.UpdateAsync(shortUrl, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "ShortUrl created with id {ShortUrlId} and long URL {ShortUrlLongUrl}",
            shortUrl.Id.Value,
            shortUrl.LongUrl);

        _shortUrlMeter.RecordShortUrlCreated(shortUrl.ShortenedUrl);

        return ShortUrlMapper.ToDto(shortUrl);
    }

    /// <inheritdoc />
    public async Task<Result<ShortUrlDto, Problem>> UpdateAsync(
        ShortUrlId shortUrlId,
        ShortUrlUpdateDto shortUrlUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // validate
        ValidationResult validationResult = await _validator.ValidateAsync(shortUrlUpdateDto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        ShortUrl? shortUrl = await _unitOfWork.ShortUrls.GetByIdAsync(shortUrlId, false, cancellationToken);
        if (shortUrl == null)
        {
            return new NotFoundProblem();
        }

        if (shortUrl.ConcurrencyToken != shortUrlUpdateDto.ConcurrencyToken)
        {
            return new ConcurrencyProblem();
        }

        // update
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            ShortUrlMapper.ApplyOnEntity(shortUrlUpdateDto, shortUrl);
            await _unitOfWork.ShortUrls.UpdateAsync(shortUrl, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "ShortUrl updated with id {ShortUrlId} and long URL {ShortUrlLongUrl}",
            shortUrl.Id.Value,
            shortUrl.LongUrl);
        _shortUrlMeter.RecordShortUrlUpdated(shortUrl.ShortenedUrl);

        return ShortUrlMapper.ToDto(shortUrl);
    }

    /// <inheritdoc />
    public async Task<Result<ShortUrlDto, Problem>> DeleteAsync(
        ShortUrlId shortUrlId,
        CancellationToken cancellationToken = default)
    {
        ShortUrl? shortUrl = await _unitOfWork.ShortUrls.GetByIdAsync(shortUrlId, false, cancellationToken);
        if (shortUrl == null)
        {
            return new NotFoundProblem();
        }

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            await _unitOfWork.ShortUrls.RemoveAsync(shortUrl, cancellationToken);
            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogDebug(
            "ShortUrl deleted with id {ShortUrlId} and long URL {ShortUrlLongUrl}",
            shortUrl.Id.Value,
            shortUrl.LongUrl);
        _shortUrlMeter.RecordShortUrlDeleted(shortUrl.ShortenedUrl);

        return ShortUrlMapper.ToDto(shortUrl);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<ShortUrlDto>, Problem>> GetPagedListAsync(
        ShortUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        PagedResult<ShortUrl> result = await _unitOfWork.ShortUrls.GetPagedListAsync(request, cancellationToken);
        return new PagedResult<ShortUrlDto>(result.TotalCount, result.Data.Select(ShortUrlMapper.ToDto).ToList());
    }

    /// <inheritdoc />
    public async Task<Result<ShortUrlDto, Problem>> GetByIdAsync(
        ShortUrlId shortUrlId,
        CancellationToken cancellationToken = default)
    {
        ShortUrl? shortUrl = await _unitOfWork.ShortUrls.GetByIdAsync(shortUrlId, false, cancellationToken);
        if (shortUrl == null)
        {
            _logger.LogDebug("ShortUrl with id {ShortUrlId} not found", shortUrlId.Value);

            return new NotFoundProblem();
        }

        return ShortUrlMapper.ToDto(shortUrl);
    }

    /// <inheritdoc />
    public async Task<Result<ShortUrlDto, Problem>> GetByShortenedUrlAsync(
        string shortenedUrl,
        CancellationToken cancellationToken = default)
    {
        // it's faster to calculate the id from the shortened url than searching database with the shortened url
        long shortUrlId;
        try
        {
            shortUrlId = Base62.DecodeBase62ToNumber<long>(shortenedUrl);
        }
        catch (FormatException)
        {
            // invalid base62 string
            return new NotFoundProblem();
        }

        Result<ShortUrlDto, Problem> result = await GetByIdAsync(new(shortUrlId), cancellationToken);
        if (result.IsSuccess)
        {
            _logger.LogDebug(
                "ShortUrl with id {ShortUrlId} and long URL {ShortUrlLongUrl} found by shortenedUrl",
                result.Value.Id.Value,
                result.Value.LongUrl);
            _shortUrlMeter.RecordShortUrlGetByShortenedUrl(result.Value.ShortenedUrl);
        }

        return result;
    }

    /// <inheritdoc />
    public Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        return _unitOfWork.ShortUrls.GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    // '_' is no Base62 character, so the placeholder never resolves as a short url and can never equal a real
    // base62(id) code on the unique index IX_ShortUrls_ShortenedUrl - overlapping creates no longer collide.
    // shortcut: the row shows the placeholder between the two commits; move to a persisted computed column
    // (base62 of the id in sql) when that window matters.
    internal static string CreateReservedPlaceholder() => $"_{Guid.NewGuid():N}"[..12];
}
