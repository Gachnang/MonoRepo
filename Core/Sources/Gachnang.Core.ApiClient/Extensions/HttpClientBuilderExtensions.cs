using Gachnang.Core.Api;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="IHttpClientBuilder" />.</summary>
public static class HttpClientBuilderExtensions
{
    /// <summary>
    ///     Adds the <see cref="ApiAudienceHandler" /> that will be used to handle
    ///     <see cref="ApiConsts.ApiAudienceParameter" />.
    /// </summary>
    /// <param name="builder">The <see cref="IHttpClientBuilder" />.</param>
    /// <param name="apiAudience">The API audience to use for the request rewriter.</param>
    /// <returns>The same builder so that multiple calls can be chained.</returns>
    public static IHttpClientBuilder AddApiAudienceHandler(this IHttpClientBuilder builder, ApiAudience apiAudience)
    {
        return builder.AddHttpMessageHandler(() => new ApiAudienceHandler(apiAudience));
    }
}
