using System.Globalization;
using Aspire.Hosting.Dotnet;
using Gachnang.Core.Api;
using Gachnang.Core.Api.Extensions;

namespace Gachnang.Aspire.Extensions;

/// <summary>
///     Provides extension methods that put a service behind the two gateways and give its Swagger UI the OAuth login
///     of the stack.
/// </summary>
internal static class ResourceBuilderExtensions
{
    /// <summary>The path a Swagger UI answers its OAuth redirect on.</summary>
    internal const string SwaggerRedirectPath = "/swagger/oauth2-redirect.html";

    /// <summary>
    ///     Registers a service as one destination of a cluster in both gateway instances, so both route it and read its
    ///     OpenAPI documents.
    /// </summary>
    /// <param name="service">The service to route to, referenced by both gateways.</param>
    /// <param name="gateway">The gateway instance to add reference to.</param>
    /// <param name="apiAudience">
    ///     The <see cref="ApiAudience" /> of the gateway; The audience the documents of the destination
    ///     are filtered by and replaces the placeholder "{apiAudience}" in the routes.
    /// </param>
    /// <param name="clusterName">
    ///     The YARP cluster the gateways route the service onto. A configuration key, never part of a
    ///     url.
    /// </param>
    /// <param name="routes">
    ///     Route patterns the gateway cannot read from the documents of the service, such as the discovery
    ///     endpoint OpenIddict answers itself.
    /// </param>
    /// <remarks>
    ///     The destination is keyed by the resource name of the service, so the keys do not depend on the order the
    ///     services are registered in and registering one service twice overwrites it instead of duplicating it.
    /// </remarks>
    public static IResourceBuilder<DotnetProjectResource> WithReferenceToGateways(
        this IResourceBuilder<DotnetProjectResource> service,
        IResourceBuilder<DotnetProjectResource> gateway,
        ApiAudience apiAudience,
        string clusterName,
        IEnumerable<string>? routes = null)
    {
        gateway.WithReference(service).WithGatewayDestination(service, clusterName, apiAudience, routes);

        return service;
    }

    /// <summary>
    ///     Writes the configuration of one destination into the environment of a gateway, in the shape
    ///     "Gachnang.Gateway.OpenApi.ReverseProxyDocumentConfig" binds.
    /// </summary>
    /// <param name="gateway">The gateway to configure.</param>
    /// <param name="service">The destination service, addressed through its <c>https</c> endpoint.</param>
    /// <param name="clusterName">The YARP cluster the destination belongs to.</param>
    /// <param name="audience">
    ///     The audience the documents of the destination are filtered by and replaces the placeholder
    ///     "{apiAudience}" in the routes.
    /// </param>
    /// <param name="routes">The <c>;</c>-separated route patterns no OpenAPI document of the destination names.</param>
    private static void WithGatewayDestination(
        this IResourceBuilder<DotnetProjectResource> gateway,
        IResourceBuilder<DotnetProjectResource> service,
        string clusterName,
        ApiAudience audience,
        IEnumerable<string>? routes = null)
    {
        // both gateways route the same patterns, so the list is read once and joined once
        string? joinedRoutes = routes is null
            ? null
            : string.Join(
                ';',
                routes.Select(route => route.Replace(
                    "{apiAudience}",
                    audience.ToStringFast(),
                    StringComparison.OrdinalIgnoreCase)));

        EndpointReference address = service.GetEndpoint("https");
        string destination = $"ReverseProxy__Clusters__{clusterName}__Destinations__{service.Resource.Name}";

        // address to route to
        gateway.WithEnvironment($"{destination}__Address", address);

        // health check endpoint
        gateway.WithEnvironment($"{destination}__Health", $"{address}/health");

        // OpenAPI endpoint to get <see cref="OpenApiDto" /> from / list of all OpenApi-Documents
        gateway.WithEnvironment($"{destination}__OpenApi", $"{address}/{OpenApiDto.Route}");

        // audience of the endpoint. OpenApi-Documents are filtered by audience, and with them the routes the
        // gateway reads out of those documents
        gateway.WithEnvironment($"{destination}__Audience", audience.ToStringFast());

        // route patterns no OpenAPI document of this destination shows, and the gateway therefore cannot read them
        if (routes != null)
        {
            gateway.WithEnvironment($"{destination}__Routes", joinedRoutes);
        }
    }

    /// <summary>
    ///     Adds the Swagger UI of a service to the dashboard and points it at the OAuth client the auth-migrator-runner
    ///     registers, so the UI logs in through the auth server.
    /// </summary>
    /// <param name="project">The service whose Swagger UI is configured.</param>
    /// <param name="authServer">The auth server that serves the authorization and token endpoints.</param>
    /// <param name="clientId">The id of the OAuth client the UI logs in with.</param>
    /// <param name="clientSecret">The secret of that OAuth client.</param>
    /// <returns>The service, for chaining.</returns>
    /// <remarks>
    ///     Configure a service here and list it with <see cref="CreateSwaggerRedirectUris" />: the client only accepts a
    ///     redirect to a listed service, so a service that is missing there fails its Swagger login with a redirect mismatch.
    /// </remarks>
    public static IResourceBuilder<DotnetProjectResource> WithSwaggerUiOAuth(
        this IResourceBuilder<DotnetProjectResource> project,
        IResourceBuilder<DotnetProjectResource> authServer,
        IResourceBuilder<ParameterResource> clientId,
        IResourceBuilder<ParameterResource> clientSecret)
    {
        project.WithUrl("/swagger", "Swagger");
        project.WithEnvironment("OpenApiOption__OAuth__ClientId", clientId);
        project.WithEnvironment("OpenApiOption__OAuth__ClientSecret", clientSecret);

        EndpointReference authServerEndpoint = authServer.GetEndpoint("https");
        project.WithEnvironment("OpenApiOption__OAuth__AuthorizationUrl", $"{authServerEndpoint}/connect/authorize");
        project.WithEnvironment("OpenApiOption__OAuth__TokenUrl", $"{authServerEndpoint}/connect/token");

        return project;
    }

    /// <summary>
    ///     Creates the redirect uris of the OAuth client as one JSON array, every service of the list with its
    ///     <c>https</c> endpoint and <c>/swagger/oauth2-redirect.html</c>.
    /// </summary>
    /// <param name="projects">The services whose Swagger UIs log in with that client.</param>
    /// <returns>The expression Aspire fills with one quoted url per service.</returns>
    /// <remarks>
    ///     The auth-migrator-runner binds a single environment variable and reads it as JSON, so the quotes belong to the
    ///     value; every url stays a format slot of the expression, so Aspire resolves the endpoint addresses.
    /// </remarks>
    public static ReferenceExpression CreateSwaggerRedirectUris(
        this IEnumerable<IResourceBuilder<DotnetProjectResource>> projects)
    {
        ReferenceExpressionBuilder expression = new();

        expression.AppendLiteral("[");

        List<EndpointReference> endpoints = [.. projects.Select(project => project.GetEndpoint("https"))];

        for (int i = 0; i < endpoints.Count; i++)
        {
            expression.AppendLiteral(i == 0 ? "\"" : ",\"");
            expression.AppendFormatted(endpoints[i]);
            expression.AppendLiteral(SwaggerRedirectPath + "\"");
        }

        expression.AppendLiteral("]");

        return expression.Build();
    }

    /// <summary>
    ///     Rewrites the <c>https</c> addresses the gateway configuration of a destination holds (<c>Address</c>,
    ///     <c>Health</c> and <c>OpenApi</c>) to plain <c>http</c>, so the deployed stack targets the port the container really
    ///     listens on while TLS ends in front of it.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> WithPlainHttpProxyTargets(
        this IResourceBuilder<DotnetProjectResource> gateway)
    {
        return gateway.PublishAsDockerComposeService((_, service) =>
        {
            foreach (string key in service
                         .Environment.Keys.Where(static key =>
                             key.StartsWith("ReverseProxy__Clusters__", StringComparison.Ordinal) &&
                             (key.EndsWith("__Address", StringComparison.Ordinal) ||
                                 key.EndsWith("__Health", StringComparison.Ordinal) ||
                                 key.EndsWith("__OpenApi", StringComparison.Ordinal)))
                         .ToArray())
            {
                service.Environment[key]
                    = service.Environment[key].Replace("https://", "http://", StringComparison.Ordinal);
            }
        });
    }

    /// <summary>
    ///     Pins the host port of a published resource, instead of the random port Compose would pick. With
    ///     <paramref name="hostAddress" /> set, the port is bound to that address only, so <c>127.0.0.1</c> keeps it on the
    ///     machine itself.
    /// </summary>
    public static IResourceBuilder<T> WithComposeHostPort<T>(
        this IResourceBuilder<T> builder,
        int hostPort,
        string? hostAddress = null)
        where T : IComputeResource
    {
        string hostPortString = hostAddress is null
            ? hostPort.ToString(CultureInfo.InvariantCulture)
            : $"{hostAddress}:{hostPort.ToString(CultureInfo.InvariantCulture)}";

        return builder.PublishAsDockerComposeService((_, service) =>
            service.Ports = [.. service.Ports.Select(port => $"{hostPortString}:{port}")]);
    }
}
