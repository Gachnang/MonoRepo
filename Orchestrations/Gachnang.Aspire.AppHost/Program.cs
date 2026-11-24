using Aspire.Hosting.Dotnet;
using Gachnang.Aspire;
using Gachnang.Aspire.Extensions;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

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
    .WithEnvironment("TZ", "Europe/Zurich")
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
    .WithEnvironment("TZ", "Europe/Zurich");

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
    string? endpointName = null)
{
    project.WithReferenceToGateways(
        gatewayPublic,
        gatewayPrivate,
        withReferenceToGatewaysIndex,
        routeName,
        endpointName);

    withReferenceToGatewaysIndex++;
}

WithReferenceToGateways(authServer, "Auth");
WithReferenceToGateways(urlshortenerServer, "UrlShortener");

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
    .WithEnvironment(
        "AuthMigratorOptions__ServiceAccounts__0__ServiceAccountPassword",
        serviceAccountAuthMigratorPassword)
    .WithEnvironment("AuthMigratorOptions__Clients__0__DisplayName", "Swagger UI")
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientId", swaggerOAuthClientId)
    .WithEnvironment("AuthMigratorOptions__Clients__0__ClientSecret", swaggerOAuthClientSecret)
    .WithEnvironment("AuthMigratorOptions__Clients__0__RedirectUris", GetSwaggerClientRedirectUris());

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