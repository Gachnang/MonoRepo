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
        EndpointReference address)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Private.ToStringFast());
    }

    public static IResourceBuilder<DotnetProjectResource> WithReverseProxyPublic(
        this IResourceBuilder<DotnetProjectResource> project,
        int index,
        string name,
        EndpointReference address)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Public.ToStringFast());
    }

    private static IResourceBuilder<DotnetProjectResource> WithReverseProxy(
        IResourceBuilder<DotnetProjectResource> project,
        int index,
        string name,
        EndpointReference address,
        string audience)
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

        // audience of the endpoint. OpenApi-Documents are filtered by audience
        project.WithEnvironment($"ReverseProxy__Clusters__{name}__Destinations__{indexStr}__Audience", audience);

        // route to match incoming requests
        project.WithEnvironment($"ReverseProxy__Routes__{name}_1__ClusterId", name);

        // match route pattern
        project.WithEnvironment(
            $"ReverseProxy__Routes__{name}_1__Match__Path",
            $"/{ApiConsts.ApiBaseRoutePrefix}/{audience}/{{**catch-all}}");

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
        string? endpointName = null)
    {
        gatewayPublic
            .WithReference(project)
            .WithReverseProxyPublic(
                withReferenceToGatewaysIndex,
                routeName,
                project.GetEndpoint(endpointName ?? "https"));

        gatewayPrivate
            .WithReference(project)
            .WithReverseProxyPrivate(
                withReferenceToGatewaysIndex,
                routeName,
                project.GetEndpoint(endpointName ?? "https"));
    }
}