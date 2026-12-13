using System.Collections.Concurrent;
using Gachnang.Core.Api.Extensions;
using Microsoft.AspNetCore.Http;

namespace Gachnang.Core.Api;

/// <summary>Middleware to enforce API audience constraints on endpoints.</summary>
internal sealed class ApiAudienceMiddleware : IMiddleware
{
    private readonly ConcurrentDictionary<Endpoint, ApiAudience[]> _cache = new();

    /// <inheritdoc />
    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        Endpoint? endpoint = context.GetEndpoint();
        if (endpoint is not null)
        {
            // get defined api audiences
            if (!_cache.TryGetValue(endpoint, out ApiAudience[]? apiAudiences))
            {
                apiAudiences = endpoint.Metadata.OfType<ApiAudience>().ToArray();
                _cache.TryAdd(endpoint, apiAudiences);
            }

            // get route parameter for apiAudience
            if (context.Request.RouteValues.TryGetValue(ApiConsts.ApiAudienceConstraint, out object? value) &&
                value is string valueStr)
            {
                if (ApiAudienceExtensions.TryParseFast(valueStr, out ApiAudience requestedAudience))
                {
                    // check if request is allowed, otherwise not found
                    if (apiAudiences.Length > 0 && !apiAudiences.Contains(requestedAudience))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return Task.CompletedTask;
                    }
                }
                else
                {
                    // Invalid audience value, return 404
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return Task.CompletedTask;
                }
            }
        }

        return next(context);
    }
}
