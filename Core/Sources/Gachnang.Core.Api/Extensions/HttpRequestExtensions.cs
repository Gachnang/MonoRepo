using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Gachnang.Core.Extensions;

/// <summary>Extension methods for <see cref="HttpRequest" />.</summary>
public static class HttpRequestExtensions
{
    /// <summary>Gets all request parameters from the query string or form data, depending on the content type of the request.</summary>
    /// <param name="httpContext">The HTTP context containing the request.</param>
    public static IEnumerable<KeyValuePair<string, StringValues>> GetRequestParameters(this HttpContext httpContext)
    {
        return httpContext.Request.HasFormContentType
            ? httpContext.Request.Form.AsEnumerable()
            : httpContext.Request.Query.AsEnumerable();
    }
}
