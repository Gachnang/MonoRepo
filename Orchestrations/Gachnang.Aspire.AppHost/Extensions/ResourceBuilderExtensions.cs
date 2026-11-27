using System.Globalization;
using Aspire.Hosting.Dotnet;
using Gachnang.Core.Api;
using Gachnang.Core.Api.Extensions;

namespace Gachnang.Aspire.Extensions;

internal static class ResourceBuilderExtensions
{
    public static IResourceBuilder<DotnetProjectResource> WithReverseProxyPrivate(
        this IResourceBuilder<DotnetProjectResource> project,
        int index,
        string name,
        EndpointReference address,
        IEnumerable<string>? routes = null)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Private.ToStringFast(), routes);
    }

    public static IResourceBuilder<DotnetProjectResource> WithReverseProxyPublic(
        this IResourceBuilder<DotnetProjectResource> project,
        int index,
        string name,
        EndpointReference address,
        IEnumerable<string>? routes = null)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Public.ToStringFast(), routes);
    }

    /// <summary>
    ///     Defines the configuration for the reverse proxy "Gachnang.Gateway.OpenApi.ReverseProxyDocumentConfig".
    /// </summary>
    private static IResourceBuilder<DotnetProjectResource> WithReverseProxy(
        IResourceBuilder<DotnetProjectResource> project,
        int index,
        string name,
        EndpointReference address,
        string audience,
        IEnumerable<string>? routes)
    {
        string indexStr = index.ToString(CultureInfo.InvariantCulture);

        // address to route to
        project.WithEnvironment($"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__Address", address);

        // health check endpoint
        project.WithEnvironment(
            $"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__Health",
            $"{address}/health");

        // OpenAPI endpoint to get <see cref="OpenApiDto" /> from / list of all OpenApi-Documents
        project.WithEnvironment(
            $"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__OpenApi",
            $"{address}/{OpenApiDto.Route}");

        // audience of the endpoint. OpenApi-Documents are filtered by audience, and with them the routes the
        // gateway reads out of those documents
        project.WithEnvironment($"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__Audience", audience);

        // route patterns no OpenAPI document of this destination shows, and the gateway therefore cannot read them
        if (routes != null)
        {
            project.WithEnvironment($"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__Routes", string.Join(';', routes));
        }

        return project;
    }

    public static EndpointReference WithEnvironmentSwaggerUi(
        this IResourceBuilder<DotnetProjectResource> project,
        IResourceBuilder<DotnetProjectResource> authServer,
        IResourceBuilder<ParameterResource> swaggerOAuthClientId,
        IResourceBuilder<ParameterResource> swaggerOAuthClientSecret,
        string? endpointNameProject = null,
        string? endpointNameAuthServer = null)
    {
        EndpointReference projectEndpoint = project.GetEndpoint(endpointNameProject ?? "https");

        project.WithUrl("/swagger", "Swagger");
        project.WithEnvironment("OpenApiOption__OAuth__ClientId", swaggerOAuthClientId);
        project.WithEnvironment("OpenApiOption__OAuth__ClientSecret", swaggerOAuthClientSecret);

        EndpointReference authServerEndpoint = authServer.GetEndpoint(endpointNameAuthServer ?? "https");

        project.WithEnvironment("OpenApiOption__OAuth__AuthorizationUrl", $"{authServerEndpoint}/connect/authorize");
        project.WithEnvironment("OpenApiOption__OAuth__TokenUrl", $"{authServerEndpoint}/connect/token");

        return projectEndpoint;
    }

    public static void WithReferenceToGateways(
        this IResourceBuilder<DotnetProjectResource> project,
        IResourceBuilder<DotnetProjectResource> gatewayPublic,
        IResourceBuilder<DotnetProjectResource> gatewayPrivate,
        int withReferenceToGatewaysIndex,
        string routeName,
        string? endpointName = null,
        IEnumerable<string>? routes = null)
    {
        gatewayPublic
            .WithReference(project)
            .WithReverseProxyPublic(
                withReferenceToGatewaysIndex,
                routeName,
                project.GetEndpoint(endpointName ?? "https"),
                routes);

        gatewayPrivate
            .WithReference(project)
            .WithReverseProxyPrivate(
                withReferenceToGatewaysIndex,
                routeName,
                project.GetEndpoint(endpointName ?? "https"),
                routes);
    }

    /// <summary>Rewrites the <c>https</c> addresses the gateway configuration of a destination holds (<c>Address</c>,
    ///     <c>Health</c> and <c>OpenApi</c>) to plain <c>http</c>, so the deployed stack targets the port the container
    ///     really listens on while TLS ends in front of it.</summary>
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
                service.Environment[key] =
                    service.Environment[key].Replace("https://", "http://", StringComparison.Ordinal);
            }
        });
    }

    /// <summary>Pins the host port of a published resource, instead of the random port Compose would pick. With
    ///     <paramref name="hostAddress" /> set, the port is bound to that address only, so <c>127.0.0.1</c> keeps it
    ///     on the machine itself.</summary>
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
