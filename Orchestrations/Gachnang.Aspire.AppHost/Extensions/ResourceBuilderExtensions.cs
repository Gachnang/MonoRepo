using System.Globalization;
using Gachnang.Core.Api;
using Gachnang.Core.Api.Extensions;

namespace Gachnang.Aspire.Extensions;

internal static class ResourceBuilderExtensions
{
    /// <inheritdoc cref="ProjectResourceBuilderExtensions.PublishAsDockerFile{T}" />
    /// <param name="builder">Resource builder</param>
    /// <param name="contextPath">Path to be used as the context for the container image build.</param>
    /// <param name="dockerfilePath">Override path for the Dockerfile if it is not in the <paramref name="contextPath" />.</param>
    /// <param name="configure">Optional action to configure the container resource</param>
    public static IResourceBuilder<T> PublishAsDockerFile<T>(
        this IResourceBuilder<T> builder,
        string contextPath,
        string? dockerfilePath = null,
        Action<IResourceBuilder<ContainerResource>>? configure = null)
        where T : ProjectResource
    {
        if (!builder.ApplicationBuilder.ExecutionContext.IsPublishMode)
        {
            return builder;
        }

        if (string.IsNullOrEmpty(dockerfilePath))
        {
            string projectFilePath = builder.Resource.GetProjectMetadata().ProjectPath;
            string projectDirectoryPath = Path.GetDirectoryName(projectFilePath) ??
                                          throw new InvalidOperationException(
                                              $"Unable to get directory name for {projectFilePath}");
            dockerfilePath = Path.GetFullPath("Dockerfile", projectDirectoryPath);
        }

        if (!Path.Exists(dockerfilePath))
        {
            throw new FileNotFoundException($"Dockerfile not found at {dockerfilePath}");
        }

        // ReSharper disable once RedundantTypeArgumentsOfMethod
        return builder.PublishAsDockerFile<T>(c =>
        {
            c.WithDockerfile(contextPath, dockerfilePath);
            configure?.Invoke(c);
        });
    }

    public static IResourceBuilder<ProjectResource> WithReverseProxyPrivate(
        this IResourceBuilder<ProjectResource> project,
        int index,
        string name,
        EndpointReference address)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Private.ToStringFast());
    }

    public static IResourceBuilder<ProjectResource> WithReverseProxyPublic(
        this IResourceBuilder<ProjectResource> project,
        int index,
        string name,
        EndpointReference address)
    {
        return WithReverseProxy(project, index, name, address, ApiAudience.Public.ToStringFast());
    }

    private static IResourceBuilder<ProjectResource> WithReverseProxy(
        IResourceBuilder<ProjectResource> project,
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
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<ProjectResource> authServer,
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
        this IResourceBuilder<ProjectResource> project,
        IResourceBuilder<ProjectResource> gatewayPublic,
        IResourceBuilder<ProjectResource> gatewayPrivate,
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