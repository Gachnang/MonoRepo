using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Publishing;
using Gachnang.Aspire;
using Gachnang.Aspire.Extensions;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// The timezone every container of the stack runs in; .NET on Linux takes it from TZ.
const string timeZoneId = "Europe/Zurich";

// => infrastructure
// ==> redis for caching
IResourceBuilder<ParameterResource> redisPassword = builder
    .AddParameter("RedisPassword", true)
    .WithDescription("Password of the Redis container.");

IResourceBuilder<RedisResource> redisServer = builder
    .AddRedis(ConfigurationConsts.RedisServiceName, ConfigurationConsts.RedisPort, redisPassword)
    .WithIconName("BookDatabase")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithContainerName(ConfigurationConsts.RedisContainerName)
    .WithDataVolume(ConfigurationConsts.RedisDataVolumeName)
    .WithEnvironment("TZ", timeZoneId)
    .WithClearCacheCommand();

// ==> sqlServer for persistence
IResourceBuilder<ParameterResource> sqlPassword = builder
    .AddParameter("SqlPassword", true)
    .WithDescription("Password of the sa login of the SQL Server container.");

IResourceBuilder<SqlServerServerResource> sqlServer = builder
    .AddSqlServer(ConfigurationConsts.SqlServerServiceName, sqlPassword, ConfigurationConsts.SqlPort)
    .WithIconName("Database")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithContainerName(ConfigurationConsts.SqlServerContainerName)
    .WithDataVolume(ConfigurationConsts.SqlServerDataVolumeName)
    .WithEnvironment("ACCEPT_EULA", "Y")
    .WithEnvironment("MSSQL_COLLATION", "SQL_Latin1_General_CP1_CI_AS")
    .WithEnvironment("TZ", timeZoneId);

// The name of the database on the container should be this value. When not provided, the name of the connection string is used.
const string databaseNameGachnang = "Gachnang";
const string databaseNameHangfire = "Gachnang.Hangfire";
IResourceBuilder<SqlServerDatabaseResource> hangfireDb = sqlServer.AddDatabase("Hangfire", databaseNameHangfire);
IResourceBuilder<SqlServerDatabaseResource> authDb = sqlServer.AddDatabase("AuthDbContext", databaseNameGachnang);
IResourceBuilder<SqlServerDatabaseResource> urlShortenerDb = sqlServer.AddDatabase(
    "UrlShortenerDbContext",
    databaseNameGachnang);

// => Other configs
// ==> Swagger UI
IResourceBuilder<ParameterResource> swaggerOAuthClientId = builder.AddParameter("SwaggerOAuthClientId");
IResourceBuilder<ParameterResource> swaggerOAuthClientSecret = builder
    .AddParameter("SwaggerOAuthClientSecret", true)
    .WithDescription("Client secret of the OAuth client the auth-migrator-runner registers for the Swagger UIs.");
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorEmail =
    builder.AddParameter("ServiceAccountAuthMigratorEmail");
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorPassword = builder
    .AddParameter("ServiceAccountAuthMigratorPassword", true)
    .WithDescription("Password of the service account the Auth data migrations run with.");

// => services
// For config see https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/getting-started?view=aspnetcore-9.0#configuration
const string gatewayServerProject = "../../Servers/Gachnang.Gateway.Server/Gachnang.Gateway.Server.csproj";

IResourceBuilder<DotnetProjectResource> gatewayPublic = builder
    .AddDotnetProject(
        "gateway-server-public",
        gatewayServerProject,
        options => options.LaunchProfileName = "Gachnang.Gateway.Server.Public")
    .WithIconName("Globe");

IResourceBuilder<DotnetProjectResource> gatewayPrivate = builder
    .AddDotnetProject(
        "gateway-server-private",
        gatewayServerProject,
        options => options.LaunchProfileName = "Gachnang.Gateway.Server.Private")
    .WithIconName("GlobeShield");

IResourceBuilder<DotnetProjectResource> authServer = builder
    .AddDotnetProject("auth-server", "../../Clients/Auth/Sources/Gachnang.Auth.Server/Gachnang.Auth.Server.csproj")
    .WithIconName("PersonLock")
    .WithReference(authDb)
    .WaitFor(authDb)
    .WithReference(hangfireDb)
    .WaitFor(hangfireDb)
    .WithReference(redisServer, "redis")
    .WaitFor(redisServer);

IResourceBuilder<DotnetProjectResource> urlshortenerServer = builder
    .AddDotnetProject(
        "urlshortener-server",
        "../../Servers/Gachnang.UrlShortener.Server/Gachnang.UrlShortener.Server.csproj")
    .WithReference(urlShortenerDb)
    .WaitFor(urlShortenerDb);

// -> Helper for gatewayRoutes
int withReferenceToGatewaysIndex = 0;

void WithReferenceToGateways(
    IResourceBuilder<DotnetProjectResource> project,
    string routeName,
    string? endpointName = null,
    IEnumerable<string>? routes = null)
{
    project.WithReferenceToGateways(
        gatewayPublic,
        gatewayPrivate,
        withReferenceToGatewaysIndex,
        routeName,
        endpointName,
        routes);

    withReferenceToGatewaysIndex++;
}

// OpenIddict serves /.well-known/openid-configuration itself, so no document of the auth server names it and the
// gateway has to be told the pattern.
WithReferenceToGateways(authServer, "Auth", "API", routes: ["/connect/{**catch-all}", "/.well-known/{**catch-all}"]);
WithReferenceToGateways(urlshortenerServer, "API", "UrlShortener");

// -> Helper for swagger
List<EndpointReference> redirectUrisSwagger = new();

void WithEnvironmentSwaggerUi(
    IResourceBuilder<DotnetProjectResource> project,
    string? endpointNameProject = null,
    string? endpointNameAuthServer = null)
{
    redirectUrisSwagger.Add(
        project.WithEnvironmentSwaggerUi(
            authServer,
            swaggerOAuthClientId,
            swaggerOAuthClientSecret,
            endpointNameProject,
            endpointNameAuthServer));
}

WithEnvironmentSwaggerUi(gatewayPublic);
WithEnvironmentSwaggerUi(gatewayPrivate);
WithEnvironmentSwaggerUi(authServer);
WithEnvironmentSwaggerUi(urlshortenerServer);

// -> Helper RedirectUris for Swagger client
ReferenceExpression.ExpressionInterpolatedStringHandler GetSwaggerClientRedirectUris()
{
    const string prefix = "\"";
    const string postfix = "/swagger/oauth2-redirect.html\"";

    ReferenceExpression.ExpressionInterpolatedStringHandler handler = new(
        2 + (redirectUrisSwagger.Count * (prefix.Length + postfix.Length + 1)),
        redirectUrisSwagger.Count);

    handler.AppendLiteral("[");

    for (int i = 0; i < redirectUrisSwagger.Count; i++)
    {
        handler.AppendLiteral(prefix);
        handler.AppendFormatted(redirectUrisSwagger[i]);
        handler.AppendLiteral(postfix);

        if (i < redirectUrisSwagger.Count - 1)
        {
            handler.AppendLiteral(",");
        }
    }

    handler.AppendLiteral("]");

    return handler;
}

// ==> auth-migrator-runner
// Registered last: it reads redirectUrisSwagger, so every Swagger UI of the stack has to be registered before it.
// TODO: Currently does not work in VisualStudio 2026 : https://developercommunity.visualstudio.com/t/10979648
IResourceBuilder<DotnetProjectResource> authMigratorRunner = builder
    .AddDotnetProject(
        "auth-migrator-runner",
        "../../Servers/Gachnang.Auth.Migrator.Runner/Gachnang.Auth.Migrator.Runner.csproj")
    .WithIconName("PersonPill")
    .WithReference(authDb)
    .WaitFor(authDb)
    .WithEnvironment("AuthMigratorOptions__ServiceAccountAuthMigratorName", serviceAccountAuthMigratorEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__0__ServiceAccountName", serviceAccountAuthMigratorEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__0__ServiceAccountEmail", serviceAccountAuthMigratorEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__0__ServiceAccountPassword", serviceAccountAuthMigratorPassword)
    .WithEnvironment("AuthMigratorOptions__Clients__0__DisplayName", "Swagger UI")
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientId", swaggerOAuthClientId)
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientSecret", swaggerOAuthClientSecret)
    .WithEnvironment("AuthMigratorOptions__Clients__0__RedirectUris", GetSwaggerClientRedirectUris());

// => deployment
// aspire publish and aspire deploy emit a stack only for resources reachable from a compute environment, so the
// compose environment and everything that shapes the deployed stack is here and not in the dev model above.
if (!builder.ExecutionContext.IsRunMode)
{
#pragma warning disable ASPIREPIPELINES003 // Remote image naming and container build options are experimental in 17.0
    // The dashboard is the only way to watch a hand deployed stack, so it gets a fixed host port too - on the
    // machine itself only: it serves logs, environment values and resource details unauthenticated.
    builder
        .AddDockerComposeEnvironment("docker")
        .WithDashboard(dashboard => dashboard.WithComposeHostPort(8888, "127.0.0.1"));

    // Only the gateways and the dashboard face the machine, the rest stays on the compose network. Compose would
    // publish them on a random host port, a hand deployed stack needs addresses that do not move between deploys.
    gatewayPublic.WithExternalHttpEndpoints().WithComposeHostPort(8080);
    gatewayPrivate.WithExternalHttpEndpoints().WithComposeHostPort(8081);

    // Only these five get built here. Redis and SQL Server are pulled, so their image names stay untouched.
    IResourceBuilder<DotnetProjectResource>[] builtProjects =
        [gatewayPublic, gatewayPrivate, authServer, urlshortenerServer, authMigratorRunner];
    IResourceBuilder<IComputeResource>[] builtImages = [.. builtProjects];

    // The image of a project comes from the SDK container publish and carries no timezone, the apps would run UTC.
    foreach (IResourceBuilder<DotnetProjectResource> project in builtProjects)
    {
        project.WithEnvironment("TZ", timeZoneId);
    }

    // TLS ends in front of the stack and the containers listen plain http, so the https addresses the development
    // model wrote into the gateway configuration become http in the deployed stack.
    gatewayPublic.WithPlainHttpProxyTargets();
    gatewayPrivate.WithPlainHttpProxyTargets();

    string imageTag = builder.Configuration["deployment:imageTag"] ?? "latest";

    foreach (IResourceBuilder<IComputeResource> image in builtImages)
    {
        image.WithRemoteImageTag(imageTag);
    }

    // Compose has no job type: the runner migrates once and stays down. Its migrations skip what is already applied,
    // but the Auth schema itself is written by the auth server on its startup, so the runner starts after that process
    // and starts over while the tables are still missing. on-failure counts attempts, never minutes: Docker doubles
    // the delay per attempt from 100 ms and caps it at a minute, so 20 of them span roughly ten minutes.
    authMigratorRunner.PublishAsDockerComposeService((_, composeService) =>
    {
        composeService.Restart = "on-failure:20";
        composeService.DependsOn[authServer.Resource.Name] = new ServiceDependency { Condition = "service_started" };
    });

    IResourceBuilder<IComputeResource>[] longRunning =
        [gatewayPublic, gatewayPrivate, authServer, urlshortenerServer, redisServer, sqlServer];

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

    // AddDatabase tells Aspire about a database, the compose publisher ships only the SQL Server container, so the
    // deployed stack needs a step of its own. Idempotent, and retried while the server is still booting.
    string[] createDatabaseStatements =
    [
        .. from database in builder.Resources.OfType<SqlServerDatabaseResource>()
        select $"IF DB_ID(N'{database.DatabaseName}') IS NULL CREATE DATABASE [{database.DatabaseName}];",
    ];

    builder
        // the sqlcmd of the tools is inside the server image itself, no second image to pull. shortcut: this image is
        // pinned while mssql follows the Aspire default, on an Aspire upgrade check that both are the same image
        .AddContainer("create-databases", "mcr.microsoft.com/mssql/server:2022-latest")
        .WithReference(sqlServer)
        .WaitFor(sqlServer)
        .WithEntrypoint("/opt/mssql-tools18/bin/sqlcmd")
        .WithArgs(
            "-C",
            // the Compose service name, and the port the container listens on - not the port of the development host
            "-S",
            ReferenceExpression.Create($"{sqlServer.Resource.Name},1433"),
            "-U",
            "sa",
            "-P",
            ReferenceExpression.Create($"{sqlPassword}"),
            "-Q",
            string.Join(" ", createDatabaseStatements.Distinct(StringComparer.Ordinal)))
        .WithIconName("Database")
        // Compose starts this the moment the SQL Server container is up, not the moment it answers, and the doubling
        // delay of on-failure reaches its one minute cap after ten attempts: 30 of them outlast the first-boot setup
        // of SQL Server by far. Nothing downstream starts before this one exits 0.
        .PublishAsDockerComposeService((_, composeService) => composeService.Restart = "on-failure:30");

    // A database has to exist before a service connects to it, and WaitFor alone only orders the process start.
    IResourceBuilder<DotnetProjectResource>[] databaseConsumers = [authServer, urlshortenerServer, authMigratorRunner];

    foreach (IResourceBuilder<DotnetProjectResource> consumer in databaseConsumers)
    {
        consumer.PublishAsDockerComposeService((_, composeService) =>
            composeService.DependsOn["create-databases"] =
                new ServiceDependency { Condition = "service_completed_successfully" });
    }

    // Images ship to the server either as archives or through a registry. Without deployment:registry the build
    // writes docker-loadable archives next to the compose file, which keeps the artifact folder copyable.
    string? registryEndpoint = builder.Configuration["deployment:registry"];
    if (string.IsNullOrWhiteSpace(registryEndpoint))
    {
        // Archives instead of a push keeps the artifact folder self contained: copy it to a server, load the tars,
        // compose up. The publishing script passes deployment:imageOutputPath to put them into its own folder.
        string imageOutputPath = builder.Configuration["deployment:imageOutputPath"] ??
                                 Path.Combine(builder.AppHostDirectory, "aspire-output", "images");

        foreach (IResourceBuilder<IComputeResource> image in builtImages)
        {
            image.WithContainerBuildOptions(context =>
            {
                context.Destination = ContainerImageDestination.Archive;
                context.OutputPath = Path.Combine(imageOutputPath, $"{image.Resource.Name}.tar");

                // The archive keeps the tag it was built with and the compose file refers to the remote tag, so both
                // have to be the same or docker load produces an image no service of the stack asks for.
                context.LocalImageTag = imageTag;
            });
        }
    }
    else
    {
#pragma warning disable ASPIRECOMPUTE003 // Container registry resources are experimental in Aspire 17.0
        IResourceBuilder<ContainerRegistryResource> registry = builder.AddContainerRegistry(
            "registry",
            registryEndpoint);

        foreach (IResourceBuilder<IComputeResource> image in builtImages)
        {
            image.WithContainerRegistry(registry);
        }
#pragma warning restore ASPIRECOMPUTE003
    }
#pragma warning restore ASPIREPIPELINES003
}

// => dashboard grouping
#pragma warning disable ASPIRERESOURCETRAITS001 // Resource traits are experimental in Aspire 17.0
redisServer.WithTags(ConfigurationConsts.Tags.Infrastructure);
redisPassword.WithTags(ConfigurationConsts.Tags.Infrastructure);
sqlServer.WithTags(ConfigurationConsts.Tags.Infrastructure);
sqlPassword.WithTags(ConfigurationConsts.Tags.Infrastructure);

hangfireDb.WithTags(ConfigurationConsts.Tags.Database);
authDb.WithTags(ConfigurationConsts.Tags.Database);
urlShortenerDb.WithTags(ConfigurationConsts.Tags.Database);

gatewayPublic.WithTags(ConfigurationConsts.Tags.Gateway);
gatewayPrivate.WithTags(ConfigurationConsts.Tags.Gateway);

authServer.WithTags(ConfigurationConsts.Tags.Service);
urlshortenerServer.WithTags(ConfigurationConsts.Tags.Service);

authMigratorRunner.WithTags(ConfigurationConsts.Tags.Job);
#pragma warning restore ASPIRERESOURCETRAITS001

await builder.Build().RunAsync().ConfigureAwait(false);