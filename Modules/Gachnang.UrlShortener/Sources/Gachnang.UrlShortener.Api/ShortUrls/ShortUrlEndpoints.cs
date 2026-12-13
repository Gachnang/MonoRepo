using System.Text.Json;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Gachnang.Core.XmlComments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using StatusCodes = Microsoft.AspNetCore.Http.StatusCodes;

namespace Gachnang.UrlShortener.ShortUrls;

[EndpointForRefit<IShortUrlServicePrivate>]
internal sealed class ShortUrlEndpoints : IShortUrlServicePrivateEndpoints
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly IShortUrlServicePrivate _shortUrlService;

    public ShortUrlEndpoints(IShortUrlServicePrivate shortUrlService, JsonSerializerOptions jsonSerializerOptions)
    {
        _shortUrlService = shortUrlService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> GetByIdAsync(HttpContext httpContext, ShortUrlId shortUrlId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _shortUrlService.GetByIdAsync(shortUrlId, httpContext.RequestAborted),
            static result => result.Match(static x => (long?)x.ConcurrencyToken, static _ => null),
            shortUrlDto => shortUrlDto.ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetByShortenedUrlAsync(HttpContext httpContext, string shortenedUrl)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _shortUrlService.GetByShortenedUrlAsync(shortenedUrl, httpContext.RequestAborted),
            static result => result.Match(static x => (long?)x.ConcurrencyToken, static _ => null),
            shortUrlDto => shortUrlDto.ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenAsync(HttpContext httpContext)
    {
        return Results.Json(
            await _shortUrlService.GetMaxConcurrencyTokenAsync(httpContext.RequestAborted),
            _jsonSerializerOptions,
            statusCode: StatusCodes.Status200OK);
    }

    /// <inheritdoc />
    public async Task<IResult> GetPagedListAsync(HttpContext httpContext, ShortUrlRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _shortUrlService.GetMaxConcurrencyTokenAsync(httpContext.RequestAborted),
            async () =>
                (await _shortUrlService.GetPagedListAsync(request, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions),
            suffix: $"{request.Take}:{request.Skip}:{request.SortOrder}:{request.FullText}:...");
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAsync(HttpContext httpContext, ShortUrlCreateDto shortUrlCreateDto)
    {
        return (await _shortUrlService.CreateAsync(shortUrlCreateDto, httpContext.RequestAborted)).ToCreatedResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateAsync(
        HttpContext httpContext,
        ShortUrlId shortUrlId,
        ShortUrlUpdateDto shortUrlUpdateDto)
    {
        return (await _shortUrlService.UpdateAsync(shortUrlId, shortUrlUpdateDto, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAsync(HttpContext httpContext, ShortUrlId shortUrlId)
    {
        return (await _shortUrlService.DeleteAsync(shortUrlId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <summary>Maps the shortened-URL redirect endpoint on the provided route builder.</summary>
    /// <param name="routeBuilder">Used to configure the routing for the API endpoints.</param>
    public static IEndpointRouteBuilder MapShortUrlRedirect(IEndpointRouteBuilder routeBuilder)
    {
        // short url redirect
        routeBuilder
            .MapGroup(string.Empty)
            .WithTags(nameof(ShortUrls))
            .HasApiAudiencePublic()
            .HasApiAudiencePrivate()
            .MapGet("/s/{shortenedUrl}", RedirectAsync)
            .Produces(StatusCodes.Status302Found)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .HasXmlComment(
                new(
                    "Redirects the user to the specified URL.",
                    parameters: new List<XmlParameterComment> { new("shortenedUrl", "The shortened URL.") }));

        return routeBuilder;
    }

    /// <summary>Redirects the user to the specified URL.</summary>
    private static async Task<IResult> RedirectAsync(
        [FromRoute] string shortenedUrl,
        [FromServices] IShortUrlServicePublic shortUrlService,
        CancellationToken cancellationToken = default)
    {
        Result<ShortUrlDto, Problem> result
            = await shortUrlService.GetByShortenedUrlAsync(shortenedUrl, cancellationToken);

        return result.IsFaulted
            ? result.Problem.ToResultProblem()
            : Results.Redirect(result.Value.LongUrl, false, true);
    }
}
