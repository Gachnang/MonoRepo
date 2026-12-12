using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Publishing;

namespace Gachnang.Aspire.Extensions;

/// <summary>Provides the Docker Compose shape of the deployed stack: everything the development model does not need.</summary>
internal static class DockerComposeDeploymentExtensions
{
    /// <summary>Host port of the public gateway, the address the probes and the docs use.</summary>
    private const int PublicGatewayHostPort = 8080;

    /// <summary>Host port of the private gateway.</summary>
    private const int PrivateGatewayHostPort = 8081;

    /// <summary>Host port of the dashboard, bound to the loopback address.</summary>
    private const int DashboardHostPort = 8888;

    /// <summary>
    ///     Image the database one-shot runs the <c>sqlcmd</c> out of; it has to stay the image SQL Server runs on, or the
    ///     one-shot pays for a second multi-gigabyte image.
    /// </summary>
    /// <remarks>
    ///     shortcut: pinned while the SQL Server container follows the Aspire default image, on an Aspire upgrade check
    ///     that both are the same image.
    /// </remarks>
    private const string SqlCmdImage = "mcr.microsoft.com/mssql/server:2022-latest";

    /// <summary>
    ///     Adds the Docker Compose environment and shapes every resource for deployment: entry points, images, restart
    ///     policies and databases.
    /// </summary>
    /// <param name="builder">The builder the app model is built on.</param>
    /// <param name="targets">The resources the stack ships.</param>
    /// <returns>The builder, for chaining.</returns>
    /// <remarks>
    ///     Call it outside run mode only: the fixed host ports and restart policies belong to the artifact
    ///     <c>aspire publish</c> and <c>aspire deploy</c> write and would collide with the development stack. The compose
    ///     environment is also what makes a resource ship at all - one unreachable from it gets no build step and no entry in
    ///     the compose file, which is why this lives in the deployment path and not in the dev model.
    /// </remarks>
    public static IDistributedApplicationBuilder WithDockerComposeDeployment(
        this IDistributedApplicationBuilder builder,
        DockerComposeDeploymentTargets targets)
    {
        string imageTag = builder.Configuration["deployment:imageTag"] ?? "latest";

        AddEntryPoints(builder, targets);
        ConfigureImages(targets, imageTag);
        ConfigureBrowserOrigins(builder, targets);
        ConfigureImageDestination(builder, targets, imageTag);
        ConfigureRestartPolicies(targets);
        AddDatabases(builder, targets);

        return builder;
    }

    /// <summary>
    ///     Adds the compose environment with its dashboard and publishes the two gateways, the only services the machine
    ///     reaches.
    /// </summary>
    private static void AddEntryPoints(IDistributedApplicationBuilder builder, DockerComposeDeploymentTargets targets)
    {
        // The dashboard is the only way to watch a hand deployed stack, so it gets a fixed host port too - on the
        // machine itself only: it serves logs, environment values and resource details unauthenticated.
        builder
            .AddDockerComposeEnvironment("docker")
            .WithDashboard(dashboard => dashboard.WithComposeHostPort(DashboardHostPort, "127.0.0.1"));

        // Only the gateways face the machine, the rest stays on the compose network. Compose would publish them on a
        // random host port, a hand deployed stack needs addresses that do not move between deploys.
        targets.GatewayPublic.WithExternalHttpEndpoints().WithComposeHostPort(PublicGatewayHostPort);
        targets.GatewayPrivate.WithExternalHttpEndpoints().WithComposeHostPort(PrivateGatewayHostPort);
    }

    /// <summary>
    ///     The projects whose image this build produces. Redis and SQL Server are pulled, so their image names stay
    ///     untouched.
    /// </summary>
    private static IResourceBuilder<DotnetProjectResource>[] BuiltProjects(DockerComposeDeploymentTargets targets)
    {
        return
        [
            targets.GatewayPublic, targets.GatewayPrivate, targets.AuthService, targets.UrlShortenerService,
            targets.AuthMigratorRunner,
        ];
    }

    /// <summary>
    ///     Gives every project of the stack an image with a release identity and a timezone, and turns the gateway
    ///     targets plain http.
    /// </summary>
    private static void ConfigureImages(DockerComposeDeploymentTargets targets, string imageTag)
    {
        // The image of a project comes from the SDK container publish and carries no timezone, the apps would run UTC.
        // Its name would be the resource with an "aspire-deploy-<timestamp>" tag, which is no release identity.
#pragma warning disable ASPIREPIPELINES003 // Remote image naming and container build options are experimental in 17.0
        foreach (IResourceBuilder<DotnetProjectResource> project in BuiltProjects(targets))
        {
            project.WithEnvironment("TZ", ConfigurationConsts.TimeZoneId);
            project.WithRemoteImageTag(imageTag);
        }
#pragma warning restore ASPIREPIPELINES003

        // TLS ends in front of the stack and the containers listen plain http, so the https addresses the development
        // model wrote into the gateway configuration become http in the deployed stack.
        targets.GatewayPublic.WithPlainHttpProxyTargets();
        targets.GatewayPrivate.WithPlainHttpProxyTargets();
    }

    /// <summary>
    ///     Points the OAuth login of the Swagger UIs at the origins a browser can reach instead of at the auth server
    ///     endpoint of the development model.
    /// </summary>
    /// <remarks>
    ///     Only the two gateways face the machine and the private one routes <c>/connect</c>, so the auth server address
    ///     the development model wrote is unreachable from outside the compose network. Both origins are parameters -
    ///     <c>GatewayPublicBaseUrl</c>, <c>GatewayPrivateBaseUrl</c> and <c>KnownProxyNetwork</c>, see
    ///     [Parameters](../README.md#parameters) - so a stack behind a name and a TLS terminator sets its own values in
    ///     <c>.env.Production</c>. The redirect uris name both gateway origins and nothing else: the Swagger UIs of the auth
    ///     server and of the shortener are not published, nothing could redirect to them.
    /// </remarks>
    private static void ConfigureBrowserOrigins(
        IDistributedApplicationBuilder builder,
        DockerComposeDeploymentTargets targets)
    {
        IResourceBuilder<ParameterResource> publicBaseUrl = builder.AddParameter("GatewayPublicBaseUrl");
        IResourceBuilder<ParameterResource> privateBaseUrl = builder.AddParameter("GatewayPrivateBaseUrl");
        IResourceBuilder<ParameterResource> knownProxyNetwork = builder
            .AddParameter("KnownProxyNetwork")
            .WithDescription(
                "Address or CIDR network the api hosts trust as proxy, for example 172.16.0.0/12, " +
                "the pool Docker allocates the compose network from.");
        string swaggerRedirect = ResourceBuilderExtensions.SwaggerRedirectPath;

        // every service WithSwaggerUiOAuth configured, the migrator runner is not one of them
        IResourceBuilder<DotnetProjectResource>[] swaggerLoginServices =
        [
            targets.GatewayPublic,
            targets.GatewayPrivate,
            targets.AuthService,
            targets.UrlShortenerService,
        ];

        foreach (IResourceBuilder<DotnetProjectResource> service in swaggerLoginServices)
        {
            service.WithEnvironment(
                "OpenApiOption__OAuth__AuthorizationUrl",
                ReferenceExpression.Create($"{privateBaseUrl}/connect/authorize"));
            service.WithEnvironment(
                "OpenApiOption__OAuth__TokenUrl",
                ReferenceExpression.Create($"{privateBaseUrl}/connect/token"));
        }

        // the same two origins are the only ones a browser may call a module api from, and the only source of
        // forwarded headers is the compose network itself - the values Production refuses to start without
        IResourceBuilder<DotnetProjectResource>[] coreApiServices = [targets.AuthService, targets.UrlShortenerService];
        foreach (IResourceBuilder<DotnetProjectResource> service in coreApiServices)
        {
            service.WithEnvironment("CorsOption__Origins__0", publicBaseUrl);
            service.WithEnvironment("CorsOption__Origins__1", privateBaseUrl);

            // services publish no ports, so a container on the compose network is the only thing that can reach
            // them; a Docker host that also runs foreign containers pins the network and narrows this parameter to it
            service.WithEnvironment("ProxyOption__KnownProxies__0", knownProxyNetwork);
        }

        // the runner binds one environment variable and reads it as JSON, so the quotes belong to the value
        targets.AuthMigratorRunner.WithEnvironment(
            "AuthMigratorOptions__Clients__0__RedirectUris",
            ReferenceExpression.Create(
                $"[\"{publicBaseUrl}{swaggerRedirect}\",\"{privateBaseUrl}{swaggerRedirect}\"]"));
    }

    /// <summary>Chooses where the built images ship: archives next to the compose file, or a registry they get pushed to.</summary>
    private static void ConfigureImageDestination(
        IDistributedApplicationBuilder builder,
        DockerComposeDeploymentTargets targets,
        string imageTag)
    {
        // Images ship to the server either as archives or through a registry. Without deployment:registry the build
        // writes docker-loadable archives next to the compose file, which keeps the artifact folder copyable.
        string? registryEndpoint = builder.Configuration["deployment:registry"];
        if (string.IsNullOrWhiteSpace(registryEndpoint))
        {
            // Archives instead of a push keeps the artifact folder self contained: copy it to a server, load the tars,
            // compose up. The publishing script passes deployment:imageOutputPath to put them into its own folder.
            string imageOutputPath = builder.Configuration["deployment:imageOutputPath"] ??
                Path.Combine(builder.AppHostDirectory, "aspire-output", "images");

#pragma warning disable ASPIREPIPELINES003 // Remote image naming and container build options are experimental in 17.0
            foreach (IResourceBuilder<DotnetProjectResource> project in BuiltProjects(targets))
            {
                project.WithContainerBuildOptions(context =>
                {
                    context.Destination = ContainerImageDestination.Archive;
                    context.OutputPath = Path.Combine(imageOutputPath, $"{project.Resource.Name}.tar");

                    // The archive keeps the tag it was built with and the compose file refers to the remote tag, so both
                    // have to be the same or docker load produces an image no service of the stack asks for.
                    context.LocalImageTag = imageTag;
                });
            }
#pragma warning restore ASPIREPIPELINES003
        }
        else
        {
#pragma warning disable ASPIRECOMPUTE003 // Container registry resources are experimental in Aspire 17.0
            IResourceBuilder<ContainerRegistryResource> registry = builder.AddContainerRegistry(
                "registry",
                registryEndpoint);

            foreach (IResourceBuilder<DotnetProjectResource> project in BuiltProjects(targets))
            {
                project.WithContainerRegistry(registry);
            }
#pragma warning restore ASPIRECOMPUTE003
        }
    }

    /// <summary>
    ///     Gives every service of the stack the restart policy of its lifetime and drops the fixed container names of the
    ///     development model.
    /// </summary>
    private static void ConfigureRestartPolicies(DockerComposeDeploymentTargets targets)
    {
        // Compose has no job type: the runner migrates once - schema and data - and stays down. Failed
        // runs exit non-zero, and on-failure is the bounded retry loop around the whole job: Docker doubles
        // the delay per attempt from 100 ms and caps it at a minute, so 20 of them span roughly ten minutes
        // of waiting for a SQL Server that is not answerable yet before the stack gives up loudly.
        targets.AuthMigratorRunner.PublishAsDockerComposeService((_, composeService) =>
        {
            composeService.Restart = "on-failure:20";
        });

        // The runner is the one-shot the auth server waits for: serving before it finished would answer
        // against an unmigrated schema and an empty right catalogue.
        targets.AuthService.PublishAsDockerComposeService((_, composeService) =>
        {
            composeService.DependsOn[targets.AuthMigratorRunner.Resource.Name]
                = new() { Condition = "service_completed_successfully" };
        });

        IResourceBuilder<IComputeResource>[] longRunning =
        [
            targets.GatewayPublic, targets.GatewayPrivate,
            targets.AuthService, targets.UrlShortenerService,
            targets.Redis, targets.SqlServer,
        ];

        foreach (IResourceBuilder<IComputeResource> service in longRunning)
        {
            service.PublishAsDockerComposeService((_, composeService) =>
            {
                composeService.Restart = "unless-stopped";

                // The fixed container name is a development convenience. Kept, it collides with the dev container of the
                // same Docker host and pins the stack to one copy per machine, so Compose names the deployed services.
                composeService.ContainerName = null;
            });
        }
    }

    /// <summary>Adds the one-shot that creates every declared database and orders every service that reads one behind it.</summary>
    /// <remarks>
    ///     <c>AddDatabase</c> tells Aspire about a database in development, the compose publisher ships only the SQL
    ///     Server container. Compose starts the one-shot the moment the server container is up, not the moment it answers, so
    ///     the step is idempotent and retried: the doubling delay of on-failure reaches its one minute cap after ten attempts,
    ///     and 30 of them outlast the first-boot setup of SQL Server by far. Nothing downstream starts before it exits 0.
    /// </remarks>
    private static void AddDatabases(IDistributedApplicationBuilder builder, DockerComposeDeploymentTargets targets)
    {
        string[] createDatabaseStatements =
        [
            .. from database in
                   builder.Resources.OfType<SqlServerDatabaseResource>()
               select
                   $"IF DB_ID(N'{database.DatabaseName}') IS NULL CREATE DATABASE [{database.DatabaseName}];",
        ];

        builder
            // the sqlcmd of the tools is inside the server image itself, no second image to pull
            .AddContainer("create-databases", SqlCmdImage)
            .WithReference(targets.SqlServer)
            .WaitFor(targets.SqlServer)
            .WithEntrypoint("/opt/mssql-tools18/bin/sqlcmd")
            .WithArgs(
                "-C",
                // the Compose service name, and the port the container listens on - not the port of the development host
                "-S",
                ReferenceExpression.Create($"{targets.SqlServer.Resource.Name},1433"),
                "-U",
                "sa",
                "-P",
                ReferenceExpression.Create($"{targets.SqlServerPassword}"),
                "-Q",
                string.Join(" ", createDatabaseStatements.Distinct(StringComparer.Ordinal)))
            .WithIconName("Database")
            .PublishAsDockerComposeService((_, composeService) => composeService.Restart = "on-failure:30");

        // A database has to exist before a service connects to it, and WaitFor alone only orders the process start.
        IResourceBuilder<DotnetProjectResource>[] databaseConsumers =
            [targets.AuthService, targets.UrlShortenerService, targets.AuthMigratorRunner];

        foreach (IResourceBuilder<DotnetProjectResource> consumer in databaseConsumers)
        {
            consumer.PublishAsDockerComposeService((_, composeService) =>
                composeService.DependsOn["create-databases"] = new() { Condition = "service_completed_successfully" });
        }
    }
}
