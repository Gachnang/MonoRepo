using System.Globalization;
using System.Reflection;
using System.Text;
using Gachnang.Core.Extensions;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.ObjectPool;

// ReSharper disable UnusedMember.Global Reason: Core-Library Public API

namespace Gachnang.Core.Caches;

/// <summary>Helper class for generating ETags.</summary>
public static class ETagHelper
{
    private static string? _assemblyWriteTime;

    private static readonly ObjectPool<StringBuilder> StringBuilderPool
        = new DefaultObjectPoolProvider().CreateStringBuilderPool(
            // initial capacity of StringBuilder
            // AssemblyWriteTime.length (max. 20) + delimiter (1) + concurrencyToken (max. 20) + delimiter (1) + language (max. 5) + delimiter (1) + suffix (approx. 20) = approx. 68
            80,
            // the maximum value for <see cref = "StringBuilder.Capacity" /> (StringBuild will be discarded if over this size)
            1024);

    /// <summary>
    ///     Retrieves the last write time of the assembly in ticks. Makes sure an ETag gets invalid when the assembly is
    ///     recompiled.
    /// </summary>
    private static string AssemblyWriteTime
    {
        get
        {
            if (_assemblyWriteTime != null)
            {
                return _assemblyWriteTime;
            }

            string assemblyLocation = Assembly.GetEntryAssembly()!.Location;
            _assemblyWriteTime = File.GetLastWriteTime(assemblyLocation).Ticks.ToString(CultureInfo.InvariantCulture);

            return _assemblyWriteTime;
        }
    }

    /// <summary>Generates an ETag string based on the concurrency token, and an optional suffix.</summary>
    /// <param name="concurrencyToken">
    ///     The maximum of the
    ///     <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> to detect changes.
    /// </param>
    /// <param name="languageDependent">
    ///     When <see langword="true" />, then the language will be added to the tag, making it
    ///     dependent on the current language.
    /// </param>
    /// <param name="suffix">Allows to add a suffix to the ETag to allow the cache to be bound to additional properties.</param>
    public static string BuildEtag(long concurrencyToken, bool languageDependent = true, string? suffix = null)
    {
        StringBuilder sb = StringBuilderPool.Get();
        try
        {
            const char delimiter = '_';
            sb.Append(AssemblyWriteTime).Append(delimiter).Append(concurrencyToken);

            if (languageDependent)
            {
                sb.Append(delimiter).Append(CultureInfo.CurrentUICulture.Name);
            }

            if (!string.IsNullOrEmpty(suffix))
            {
                sb.Append(delimiter).Append(suffix);
            }

            return sb.ToString();
        }
        finally
        {
            sb.Clear();
            StringBuilderPool.Return(sb);
        }
    }

    /// <summary>Handles ETag validation and response generation based on HTTP context.</summary>
    /// <param name="httpContext">Provides the HTTP context for accessing request and response details.</param>
    /// <param name="getConcurrencyTokenFunc">A function that retrieves the last concurrency token.</param>
    /// <param name="resultFunc">A function that generates the result.</param>
    /// <param name="languageDependent">
    ///     When <see langword="true" />, then the language will be added to the tag, making it
    ///     dependent on the current language.
    /// </param>
    /// <param name="suffix">Allows to add a suffix to the ETag to allow the cache to be bound to additional properties.</param>
    public static Task<IResult> HandleEtagAsync<TProblem>(
        this HttpContext httpContext,
        Func<Task<Result<long?, TProblem>>> getConcurrencyTokenFunc,
        Func<Task<IResult>> resultFunc,
        bool languageDependent = true,
        string? suffix = null)
    {
        return httpContext.HandleEtagAsync(
            async () => (await getConcurrencyTokenFunc()).IfFaulted((long?)null),
            resultFunc,
            languageDependent,
            suffix);
    }

    /// <summary>Handles ETag validation and response generation based on HTTP context.</summary>
    /// <param name="httpContext">Provides the HTTP context for accessing request and response details.</param>
    /// <param name="getConcurrencyTokenFunc">A function that retrieves the last concurrency token.</param>
    /// <param name="resultFunc">A function that generates the result.</param>
    /// <param name="languageDependent">
    ///     When <see langword="true" />, then the language will be added to the tag, making it
    ///     dependent on the current language.
    /// </param>
    /// <param name="suffix">Allows to add a suffix to the ETag to allow the cache to be bound to additional properties.</param>
    public static async Task<IResult> HandleEtagAsync(
        this HttpContext httpContext,
        Func<Task<long?>> getConcurrencyTokenFunc,
        Func<Task<IResult>> resultFunc,
        bool languageDependent = true,
        string? suffix = null)
    {
        // When no concurrency token is available, we use fallback 0
        long? currentConcurrencyToken = await getConcurrencyTokenFunc() ?? 0;
        string currentEtag = BuildEtag(currentConcurrencyToken.Value, languageDependent, suffix);

        string? ifNoneMatch = httpContext.Request.Headers.IfNoneMatch;
        if (!string.IsNullOrEmpty(ifNoneMatch) && currentEtag.Equals(ifNoneMatch, StringComparison.Ordinal))
        {
            // ETag matches, so nothing changed => return 304 Not Modified
            httpContext.Response.Headers.CacheControl = "no-cache";
            return TypedResults.StatusCode(StatusCodes.Status304NotModified);
        }

        // else no ETag provided by client or ETag does not match, so something changed => return the result with the new ETag when result is success
        IResult result = await resultFunc();
        if (result is not IStatusCodeHttpResult statusCodeHttpResult ||
            !statusCodeHttpResult.StatusCode.HasValue ||
            (statusCodeHttpResult.StatusCode.Value >= 200 && statusCodeHttpResult.StatusCode.Value < 400))
        {
            httpContext.Response.Headers.ETag = currentEtag;
        }

        return result;
    }

    /// <summary>Handles ETag validation and response generation based on HTTP context.</summary>
    /// <param name="httpContext">Provides the HTTP context for accessing request and response details.</param>
    /// <param name="getEntityFunc">A function that retrieves the entity.</param>
    /// <param name="getConcurrencyTokenFunc">A function that retrieves the last concurrency token.</param>
    /// <param name="resultFunc">A function that generates the result.</param>
    /// <param name="languageDependent">
    ///     When <see langword="true" />, then the language will be added to the tag, making it
    ///     dependent on the current language.
    /// </param>
    /// <param name="suffix">Allows to add a suffix to the ETag to allow the cache to be bound to additional properties.</param>
    public static async Task<IResult> HandleEtagAsync<T>(
        this HttpContext httpContext,
        Func<Task<T>> getEntityFunc,
        Func<T, long?> getConcurrencyTokenFunc,
        Func<T, IResult> resultFunc,
        bool languageDependent = true,
        string? suffix = null)
    {
        T entity = await getEntityFunc();
        // When no concurrency token is available, we use fallback 0
        long? currentConcurrencyToken = getConcurrencyTokenFunc(entity) ?? 0;
        string currentEtag = BuildEtag(currentConcurrencyToken.Value, languageDependent, suffix);

        string? ifNoneMatch = httpContext.Request.Headers.IfNoneMatch;
        if (!string.IsNullOrEmpty(ifNoneMatch) && currentEtag.Equals(ifNoneMatch, StringComparison.Ordinal))
        {
            // ETag matches, so nothing changed => return 304 Not Modified
            httpContext.Response.Headers.CacheControl = "no-cache";
            return TypedResults.StatusCode(StatusCodes.Status304NotModified);
        }

        // else no ETag provided by client or ETag does not match, so something changed => return the result with the new ETag when result is success
        IResult result = resultFunc(entity);
        if (result is not IStatusCodeHttpResult statusCodeHttpResult ||
            !statusCodeHttpResult.StatusCode.HasValue ||
            (statusCodeHttpResult.StatusCode.Value >= 200 && statusCodeHttpResult.StatusCode.Value < 400))
        {
            httpContext.Response.Headers.ETag = currentEtag;
        }

        return result;
    }
}
