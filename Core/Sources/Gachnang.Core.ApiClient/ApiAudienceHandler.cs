using Gachnang.Core.Api;
using Gachnang.Core.Api.Extensions;

namespace Gachnang.Core;

/// <summary>
///     Rewrites the API audience route parameters of a Refit request URI.
///     <para>
///         The route templates defined in <see cref="ApiConsts.ApiAudienceParameter" /> contain constrained tokens.
///         Because no method parameter can match those tokens, the Refit client must be created with
///         <see cref="Refit.RefitSettings.AllowUnmatchedRouteParameters" /> set to <see langword="true" />, which leaves
///         the tokens in the URI verbatim. This handler replaces them with the configured audience before the request is
///         sent.
///     </para>
/// </summary>
public sealed class ApiAudienceHandler : DelegatingHandler
{
    private readonly string _audience;

    /// <summary>Initializes a new instance of the <see cref="ApiAudienceHandler" /> class.</summary>
    /// <param name="apiAudience">The audience used for the route parameter, e.g. "public" or "private".</param>
    public ApiAudienceHandler(ApiAudience apiAudience)
    {
        _audience = apiAudience.ToStringFast();
    }

    /// <summary>Initializes a new instance of the <see cref="ApiAudienceHandler" /> class.</summary>
    /// <param name="apiAudience">The audience used for the route parameter, e.g. "public" or "private".</param>
    /// <param name="innerHandler">The inner handler to delegate the request to.</param>
    public ApiAudienceHandler(ApiAudience apiAudience, HttpMessageHandler innerHandler) : base(innerHandler)
    {
        _audience = apiAudience.ToStringFast();
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.RequestUri is not null && !string.IsNullOrEmpty(request.RequestUri.OriginalString))
        {
            // OriginalString preserves the route tokens verbatim (braces and constraint included),
            // because Refit leaves unmatched parameters unescaped.
            string uri = request.RequestUri.OriginalString;
            uri = ReplaceToken(uri, ApiConsts.ApiAudienceParameter, _audience);

            request.RequestUri = new(uri);
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private static string ReplaceToken(string uri, string token, string replacement)
    {
        return !string.IsNullOrEmpty(token) ? uri.Replace(token, replacement, StringComparison.Ordinal) : uri;
    }
}
