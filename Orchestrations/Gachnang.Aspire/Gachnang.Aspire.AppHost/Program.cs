using Projects;
using Gachnang.Aspire;
using Gachnang.Aspire.Extensions;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// => DockerCompose
builder
    .AddDockerComposeEnvironment("compose")
    .ConfigureComposeFile(composeFile =>
    {
        composeFile.Services.Remove(ConfigurationConsts.RedisServiceName.ToLowerInvariant());
        composeFile.Volumes.Remove(ConfigurationConsts.RedisDataVolumeName);

        composeFile.Services.Remove(ConfigurationConsts.SqlServerServiceName.ToLowerInvariant());
        composeFile.Volumes.Remove(ConfigurationConsts.SqlServerDataVolumeName);
    });

// => infrastructure
// ==> redis for caching
IResourceBuilder<ParameterResource> redisPassword = builder.AddParameter("RedisPassword", true);
IResourceBuilder<RedisResource> redisServer = builder
    .AddRedis(ConfigurationConsts.RedisServiceName, ConfigurationConsts.RedisPort, redisPassword)
    .WithIconName("BookDatabase")
    .PublishAsConnectionString()
    .WithLifetime(ContainerLifetime.Persistent)
    .WithContainerName(ConfigurationConsts.RedisContainerName)
    .WithDataVolume(ConfigurationConsts.RedisDataVolumeName)
    .WithContainerRuntimeArgs("-p", $"{ConfigurationConsts.RedisPort + ConfigurationConsts.BindPortOffset}:6379")
    .WithEnvironment("TZ", "Europe/Zurich")
    .WithClearCacheCommand();

// ==> sqlServer for persistence
IResourceBuilder<ParameterResource> sqlPassword = builder.AddParameter("SqlPassword", true);
IResourceBuilder<SqlServerServerResource> sqlServer = builder
    .AddSqlServer(ConfigurationConsts.SqlServerServiceName, sqlPassword, ConfigurationConsts.SqlPort)
    .WithIconName("Database")
    .PublishAsConnectionString()
    .WithLifetime(ContainerLifetime.Persistent)
    .WithContainerName(ConfigurationConsts.SqlServerContainerName)
    .WithDataVolume(ConfigurationConsts.SqlServerDataVolumeName)
    .WithContainerRuntimeArgs("-p", $"{ConfigurationConsts.SqlPort + ConfigurationConsts.BindPortOffset}:1433")
    .WithEnvironment("ACCEPT_EULA", "Y")
    .WithEnvironment("MSSQL_COLLATION", "SQL_Latin1_General_CP1_CI_AS")
    .WithEnvironment("TZ", "Europe/Zurich");

// The name of the database on the container should be this value. When not provided, the name of the connection string is used.
const string databaseNameGachnang = "Gachnang";
const string databaseNameHangfire = "Gachnang.Hangfire";
IResourceBuilder<SqlServerDatabaseResource> hangfireDb = sqlServer.AddDatabase("Hangfire", databaseNameHangfire);

// => Other configs
// ==> Swagger UI
IResourceBuilder<ParameterResource> swaggerOAuthClientId = builder.AddParameter("SwaggerOAuthClientId");
IResourceBuilder<ParameterResource> swaggerOAuthClientSecret = builder.AddParameter("SwaggerOAuthClientSecret", true);

// => Configure services
// ==> gateway-server
// For config see https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/getting-started?view=aspnetcore-9.0#configuration
IResourceBuilder<ProjectResource> gatewayPublic = builder
    .AddProject<Gachnang_Gateway_Server>("gateway-server-public", "Gachnang.Gateway.Server.Public")
    .WithIconName("Globe");

IResourceBuilder<ProjectResource> gatewayPrivate = builder
    .AddProject<Gachnang_Gateway_Server>("gateway-server-private", "Gachnang.Gateway.Server.Private")
    .WithIconName("GlobeShield");

// -> Helper for gatewayRoutes
int withReferenceToGatewaysIndex = 0;

void WithReferenceToGateways(IResourceBuilder<ProjectResource> project, string routeName, string? endpointName = null)
{
    project.WithReferenceToGateways(
        gatewayPublic,
        gatewayPrivate,
        withReferenceToGatewaysIndex,
        routeName,
        endpointName);

    withReferenceToGatewaysIndex++;
}

// ==> auth-server
IResourceBuilder<SqlServerDatabaseResource> authDb = sqlServer.AddDatabase("AuthDbContext", databaseNameGachnang);
IResourceBuilder<ProjectResource> authServer = builder
    .AddProject<Gachnang_Auth_Server>("auth-server")
    .WithIconName("PersonLock")
    .WithReference(authDb)
    .WaitFor(authDb)
    .WithReference(hangfireDb)
    .WaitFor(hangfireDb)
    .WithReference(redisServer, "redis")
    .WaitFor(redisServer);

WithReferenceToGateways(authServer, "Auth");

// -> Helper for swagger
List<EndpointReference> redirectUrisSwagger = new();

void WithEnvironmentSwaggerUi(
    IResourceBuilder<ProjectResource> project,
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

// ==> auth-migrator-runner
// TODO: Currently does not work in VisualStudio 2026 : https://developercommunity.visualstudio.com/t/10979648 
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorEmail =
    builder.AddParameter("ServiceAccountAuthMigratorEmail", true);
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorPassword =
    builder.AddParameter("ServiceAccountAuthMigratorPassword", true);

IResourceBuilder<ParameterResource> serviceAccountLegacyEmail = builder.AddParameter("ServiceAccountLegacyEmail", true);
IResourceBuilder<ParameterResource> serviceAccountLegacyPassword =
    builder.AddParameter("ServiceAccountLegacyPassword", true);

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

builder
    .AddProject<Gachnang_Auth_Migrator_Runner>("auth-migrator-runner")
    .WithIconName("PersonPill")
    .WithReference(authDb)
    .WaitFor(authDb)
    .WithEnvironment("AuthMigratorOptions__ServiceAccountAuthMigratorName", serviceAccountAuthMigratorEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__0__ServiceAccountName", serviceAccountAuthMigratorEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__0__ServiceAccountEmail", serviceAccountAuthMigratorEmail)
    .WithEnvironment(
        "AuthMigratorOptions__ServiceAccounts__0__ServiceAccountPassword",
        serviceAccountAuthMigratorPassword)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__1__ServiceAccountName", serviceAccountLegacyEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__1__ServiceAccountEmail", serviceAccountLegacyEmail)
    .WithEnvironment("AuthMigratorOptions__ServiceAccounts__1__ServiceAccountPassword", serviceAccountLegacyPassword)
    .WithEnvironment("AuthMigratorOptions__Clients__0__DisplayName", "Swagger UI")
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientId", swaggerOAuthClientId)
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientSecret", swaggerOAuthClientSecret)
    .WithEnvironment("AuthMigratorOptions__Clients__0__RedirectUris", GetSwaggerClientRedirectUris());

// ==> gachnang-urlshortener-server
IResourceBuilder<SqlServerDatabaseResource> urlShortenerDb = sqlServer.AddDatabase(
    "UrlShortenerDbContext",
    databaseNameGachnang);
IResourceBuilder<ProjectResource> urlshortenerServer = builder
    .AddProject<Gachnang_UrlShortener_Server>("urlshortener-server")
    .WithReference(urlShortenerDb)
    .WaitFor(urlShortenerDb);

WithReferenceToGateways(urlshortenerServer, "UrlShortner");
WithEnvironmentSwaggerUi(urlshortenerServer);

await builder.Build().RunAsync().ConfigureAwait(false);