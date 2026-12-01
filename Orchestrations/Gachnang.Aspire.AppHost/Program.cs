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
    .WithEnvironment("TZ", ConfigurationConsts.TimeZoneId)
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
    .WithEnvironment("TZ", ConfigurationConsts.TimeZoneId);

// The name of the database on the container should be this value. When not provided, the name of the connection string is used.
const string databaseNameGachnang = "Gachnang";
const string databaseNameHangfire = "Gachnang.Hangfire";
IResourceBuilder<SqlServerDatabaseResource> hangfireDb = sqlServer.AddDatabase("Hangfire", databaseNameHangfire);
IResourceBuilder<SqlServerDatabaseResource> authDb = sqlServer.AddDatabase("AuthDbContext", databaseNameGachnang);
IResourceBuilder<SqlServerDatabaseResource> urlShortenerDb = sqlServer.AddDatabase(
    "UrlShortenerDbContext",
    databaseNameGachnang);

// => parameters of the OAuth client and the service account the Auth data migrations run with
IResourceBuilder<ParameterResource> swaggerOAuthClientId = builder.AddParameter("SwaggerOAuthClientId");
IResourceBuilder<ParameterResource> swaggerOAuthClientSecret = builder
    .AddParameter("SwaggerOAuthClientSecret", true)
    .WithDescription("Client secret of the OAuth client the auth-migrator-runner registers for the Swagger UIs.");
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorEmail =
    builder.AddParameter("ServiceAccountAuthMigratorEmail");
IResourceBuilder<ParameterResource> serviceAccountAuthMigratorPassword = builder
    .AddParameter("ServiceAccountAuthMigratorPassword", true)
    .WithDescription("Password of the service account the Auth data migrations run with.");

// => gateways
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

// => services
// ==> auth-server
const string authServerName = "auth-server";
// OpenIddict serves "/.well-known/openid-configuration" and the "/connect" endpoints itself. 
IReadOnlyList<string> authServerRoutes = ["/connect/{**catch-all}", "/.well-known/{**catch-all}", "/api/{apiAudience}/auth/{**catch-all}"];
IResourceBuilder<DotnetProjectResource> authServer = builder
    .AddDotnetProject(authServerName, "../../Clients/Auth/Sources/Gachnang.Auth.Server/Gachnang.Auth.Server.csproj")
    .WithIconName("PersonLock")
    .WithReference(authDb)
    .WaitFor(authDb)
    .WithReference(hangfireDb)
    .WaitFor(hangfireDb)
    .WithReference(redisServer, "redis")
    .WaitFor(redisServer)
    .WithReferenceToGateways(gatewayPublic, Gachnang.Core.Api.ApiAudience.Public, authServerName, authServerRoutes)
    .WithReferenceToGateways(gatewayPrivate, Gachnang.Core.Api.ApiAudience.Private, authServerName, authServerRoutes);

// ==> url-shortener-server
const string urlShortenerServerName = "url-shortener-server";
// "/s" is the route of the shortener service, and "/api/url-shortener" is the route of the API that creates and manages short urls 
IReadOnlyList<string> urlShortenerServerRoutes = ["/s/{**catch-all}", "/api/{apiAudience}/url-shortener/{**catch-all}"];
IResourceBuilder<DotnetProjectResource> urlShortenerServer = builder
    .AddDotnetProject(urlShortenerServerName, "../../Servers/Gachnang.UrlShortener.Server/Gachnang.UrlShortener.Server.csproj")
    .WithReference(urlShortenerDb)
    .WaitFor(urlShortenerDb)
    .WithReferenceToGateways(gatewayPublic, Gachnang.Core.Api.ApiAudience.Public, urlShortenerServerName, urlShortenerServerRoutes)
    .WithReferenceToGateways(gatewayPrivate, Gachnang.Core.Api.ApiAudience.Private, urlShortenerServerName, urlShortenerServerRoutes);

// => swagger ui
// One list drives both halves of the login: every service in it gets its Swagger UI pointed at the OAuth client, and
// that client gets one redirect uri per service. A service missing here cannot log in from its own Swagger UI.
IResourceBuilder<DotnetProjectResource>[] swaggerUiServices =
    [gatewayPublic, gatewayPrivate, authServer, urlShortenerServer];

foreach (IResourceBuilder<DotnetProjectResource> service in swaggerUiServices)
{
    service.WithSwaggerUiOAuth(authServer, swaggerOAuthClientId, swaggerOAuthClientSecret);
}

// => auth-migrator-runner
// Registered last: it reads the redirect uris of the swagger ui section above.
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
    .WithEnvironment("AuthMigratorOptions__Clients__0__RedirectUris", swaggerUiServices.CreateSwaggerRedirectUris());

// The runner writes the Auth schema first and then the data the schema cannot express, so the auth
// server starts only once the runner exited 0. The runner works in-process against the database and
// never calls the auth server, which keeps this order cycle-free.
authServer.WaitForCompletion(authMigratorRunner);

// => deployment
// aspire publish and aspire deploy emit a stack only for resources reachable from a compute environment, so the
// compose environment and everything that shapes the deployed stack is in this call and not in the dev model above.
if (!builder.ExecutionContext.IsRunMode)
{
    builder.WithDockerComposeDeployment(
        new(
            GatewayPublic: gatewayPublic,
            GatewayPrivate: gatewayPrivate,
            AuthService: authServer,
            UrlShortenerService: urlShortenerServer,
            AuthMigratorRunner: authMigratorRunner,
            Redis: redisServer,
            SqlServer: sqlServer,
            SqlServerPassword: sqlPassword));
}

// => dashboard grouping
#pragma warning disable ASPIRERESOURCETRAITS001 // Resource traits are experimental in 17.0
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
urlShortenerServer.WithTags(ConfigurationConsts.Tags.Service);

authMigratorRunner.WithTags(ConfigurationConsts.Tags.Job);
#pragma warning restore ASPIRERESOURCETRAITS001

await builder.Build().RunAsync().ConfigureAwait(false);