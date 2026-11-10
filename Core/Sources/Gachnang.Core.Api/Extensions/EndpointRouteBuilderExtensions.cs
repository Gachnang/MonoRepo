using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Gachnang.Core.Api;
using Gachnang.Core.OpenApiTransformers;
using Gachnang.Core.XmlComments;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="IEndpointRouteBuilder" />.</summary>
public static class EndpointRouteBuilderExtensions
{
    /// <summary>Indicates that the specified API has a public audience.</summary>
    /// <typeparam name="TBuilder">The extended type.</typeparam>
    /// <param name="builder">The extended endpoint convention builder.</param>
    public static TBuilder HasApiAudiencePublic<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.HasApiAudience(ApiAudience.Public);
    }

    /// <summary>Indicates that the specified API has a private audience.</summary>
    /// <typeparam name="TBuilder">The extended type.</typeparam>
    /// <param name="builder">The extended endpoint convention builder.</param>
    public static TBuilder HasApiAudiencePrivate<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.HasApiAudience(ApiAudience.Private);
    }

    /// <summary>
    ///     Indicates that the specified API has a specified audience.
    ///     <para>
    ///         Manipulates the route metadata with <see cref="ApiAudience" /> inside
    ///         <see cref="ApiAudienceDescriptionProvider" />.
    ///     </para>
    /// </summary>
    /// <typeparam name="TBuilder">The extended type.</typeparam>
    /// <param name="builder">The extended endpoint convention builder.</param>
    /// <param name="apiAudience"> The audience of the API. </param>
    public static TBuilder HasApiAudience<TBuilder>(this TBuilder builder, ApiAudience apiAudience)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.WithMetadata(apiAudience);
    }

    /// <summary>
    ///     Indicates that the specified API has a localization.
    ///     <para>Adds the query parameter <see cref="Gachnang.Core.OpenApiTransformers.RequestLocalizationTransformer" />.</para>
    /// </summary>
    /// <typeparam name="TBuilder">The extended type.</typeparam>
    /// <param name="builder">The extended endpoint convention builder.</param>
    public static TBuilder HasLocalization<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.WithMetadata(RequestLocalizationTransformer.RequestLocalizationMarker);
    }

    /// <summary>
    ///     Adds an <see cref="XmlComment" /> to <see cref="EndpointBuilder.Metadata" /> indicates that the specified API
    ///     has xmlComment used to add description to the endpoint.
    /// </summary>
    /// <typeparam name="TBuilder">The extended type.</typeparam>
    /// <param name="builder">The extended endpoint convention builder.</param>
    /// <param name="xmlComment"> The xmlComment of the API. </param>
    public static TBuilder HasXmlComment<TBuilder>(this TBuilder builder, XmlComment xmlComment)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.WithMetadata(xmlComment);
    }
}