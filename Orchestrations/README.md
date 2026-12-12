# Orchestrations

_Aspire app host that starts the whole stack, plus the shared host defaults_

Publishing the same app model to Docker is in [Deployment](Deployment.md).

## Introduction

`Orchestrations/` holds two projects:

| Project                                                       | Role                                            |
| ------------------------------------------------------------- | ----------------------------------------------- |
| [Gachnang.Aspire.AppHost](Gachnang.Aspire.AppHost) | starts containers and every service, wires connection strings, gateway routes and OAuth parameters. `Microsoft.NET.Sdk` with the Aspire 17.0 `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet` packages; the whole orchestration is `Program.cs` (the resource graph), `ConfigurationConsts.cs` and the classes in `Extensions/` (gateway and Swagger wiring, the Docker Compose deployment) |
| [Gachnang.Aspire.ServiceDefaults](Gachnang.Aspire.ServiceDefaults) | the shared host configuration each service gets through `builder.AddServiceDefaults()`; `IsAspireSharedProject` |

`Orchestrations/aspire.config.json` (`appHost.path`) and `Orchestrations/.aspire/settings.json` (`appHostPath`) point the Aspire CLI and Visual Studio at the AppHost project, so `aspire run` and F5 find it without an argument.

## Starting the stack

Prerequisites: a .NET SDK satisfying `global.json` (`10.0.203`, `rollForward: latestMinor`), a running Docker engine - Redis and SQL Server are containers - and the Aspire CLI `17.0`. Dashboard and developer control plane come from the CLI bundle, so `dotnet run` needs the CLI installed as well.

```powershell
dotnet build Gachnang.slnx -m:2
dotnet run --project Orchestrations/Gachnang.Aspire.AppHost
```

`aspire run` (foreground) or `aspire start` (detached, inspect with `aspire ps` / `aspire logs`, stop with `aspire stop`) do the same from `Orchestrations/`.

The dashboard opens at `https://localhost:17186` (the `https` launch profile; the OTLP endpoint is `https://localhost:21030` and Microsoft's telemetry opt-out is on) behind a browser token - use the URL with `?t=` that `aspire start` prints. Service ports under the dashboard are dynamic - open the service links from the dashboard rather than hard-coding them. The launch profiles of the individual services (`Servers/*/Properties/launchSettings.json`) are what makes the fixed local ports work when running a service alone: gateway private `8000`, gateway public `8005`, auth `8010`, urlshortener `8020`.

## Resources

| Resource                | Kind                                     | Notes                                                     |
| ----------------------- | ---------------------------------------- | --------------------------------------------------------- |
| `redis`                 | container `Gachnang.Aspire.redis`        | `AddRedis("redis", 7000, secret RedisPassword)`, `ContainerLifetime.Persistent`, data volume `Gachnang.Aspire.redis.DataVolume`, extra `WithClearCacheCommand()`; only `auth-server` references it, under the connection-string name `redis` (`.WithReference(redisServer, "redis")`) |
| `mssql`                 | container `Gachnang.Aspire.mssql`        | `AddSqlServer(secret SqlPassword, 7001)`, persistent, `ACCEPT_EULA=Y`, `MSSQL_COLLATION=SQL_Latin1_General_CP1_CI_AS` |
| `AuthDbContext`         | database `Gachnang`                      | the Auth module schema                                    |
| `UrlShortenerDbContext` | database `Gachnang`                      | same database, separate schema `UrlShortener`              |
| `Hangfire`              | database `Gachnang.Hangfire`             | job storage for the scheduler                              |
| `gateway-server-public` | `Gachnang.Gateway.Server`, launch profile `Gachnang.Gateway.Server.Public` | see [gateway](../Servers/Gachnang.Gateway.Server/README.md) |
| `gateway-server-private` | same csproj, launch profile `Gachnang.Gateway.Server.Private` | second instance of one project, private audience routes   |
| `auth-server`           | project `Gachnang.Auth.Server`           | waits for `AuthDbContext`, `Hangfire`, `redis` and the completion of `auth-migrator-runner`; route name `Auth` |
| `auth-migrator-runner`  | project `Gachnang.Auth.Migrator.Runner`  | waits for `AuthDbContext`; applies the Auth EF schema, then the data migrations, and exits - `1` on failure; `auth-server` waits for its completion; registered last because it reads the redirect-uri list |
| `urlshortener-server`   | project `Gachnang.UrlShortener.Server`   | waits for `UrlShortenerDbContext`; route name `UrlShortener` |

Services are Aspire project v2 resources: `builder.AddDotnetProject(name, path, options)` resolves the csproj by a path relative to the AppHost instead of through a `ProjectReference`, and Aspire builds them itself - the AppHost therefore references no service project. Container, volume and host-port values live in [ConfigurationConsts](Gachnang.Aspire.AppHost/ConfigurationConsts.cs); `WithTags` groups the dashboard into `Infrastructure`, `Database`, `Gateway`, `Service` and `Job`.

Containers get `TZ=Europe/Zurich`. The `port` argument of `AddRedis` and `AddSqlServer` is the host port the container is bound to, so Redis answers on `127.0.0.1:7000` and SQL Server on `127.0.0.1:7001` - tools outside Aspire (SSMS, `redis-cli`) connect there while services keep using the Aspire-provided connection strings. Neither container pins an image tag: both follow the default image of the Aspire version the AppHost builds against.

## Parameters

`appsettings.json` of the AppHost carries the development values of all nine parameters - `SqlPassword`, `RedisPassword`, `SwaggerOAuthClientId`, `SwaggerOAuthClientSecret`, `ServiceAccountAuthMigratorEmail`, `ServiceAccountAuthMigratorPassword`, `GatewayPublicBaseUrl`, `GatewayPrivateBaseUrl` and `KnownProxyNetwork` - so a fresh clone starts without any setup. None of it is worth protecting; the four credentials are still declared with `builder.AddParameter(name, secret: true)`, which keeps their values out of the dashboard and out of the resource's printed environment, while `SwaggerOAuthClientId` and `ServiceAccountAuthMigratorEmail` are plain configuration.

Aspire resolves a parameter from the `Parameters__*` environment variables, then from configuration - `appsettings.json` or the AppHost secret store at `%USERPROFILE%\.aspire\secrets\<UserSecretsId>\<environment>.json`, here `FD54196E-7F43-4C71-904D-4105EFE3A60E` with environment `Development` - and prompts in the dashboard only when no value exists at all. The store is how one machine runs different values than the committed ones, written from `Orchestrations/Gachnang.Aspire.AppHost`:

```powershell
aspire secret set Parameters:SqlPassword <value>
```

Deployment reads three further optional keys outside `Parameters:` - `deployment:imageTag`, `deployment:imageOutputPath` and `deployment:registry` - which [Deployment](Deployment.md#configuration) documents.

`GatewayPublicBaseUrl` (`https://localhost:8080`), `GatewayPrivateBaseUrl` (`https://localhost:8081`) and `KnownProxyNetwork` (`172.16.0.0/12`) are read only outside run mode: a browser reaches the stack through the gateways alone, so the deployed OAuth login and its redirect uris are built from the two base urls, the api hosts get them as their allowed CORS origins, and `KnownProxyNetwork` - the address pool Docker allocates the compose network from - is the proxy the api hosts trust for forwarded headers, while the development model keeps pointing at the auth server endpoint itself and trusts loopback - see [Deployment](Deployment.md#addresses).

## Gateway and Swagger wiring

The services contain no gateway or OAuth knowledge; [Extensions/ResourceBuilderExtensions.cs](Gachnang.Aspire.AppHost/Extensions/ResourceBuilderExtensions.cs) injects it from the outside:

- `service.WithReferenceToGateways(gateway, apiAudience, clusterName, routes?)` registers the service as one destination of `clusterName` in that gateway instance and writes the YARP configuration into its environment: `ReverseProxy__Clusters__{clusterName}__Destinations__{resourceName}__{Address,Health,OpenApi,Audience,Routes}` (health at `{address}/health`, document list at `{address}/openapi`, audience from `ApiAudience.ToStringFast()`). The destination is keyed by the resource name of the service, so no counter and no registration order is involved. Call it once per gateway instance. `routes` IS the route table of that destination: every `{apiAudience}` in a pattern is replaced with the audience of the instance the line writes to, and a prefix no pattern names is not routed - see [Gachnang.Gateway.Server](../Servers/Gachnang.Gateway.Server/README.md#how-the-routes-get-there).
- `service.WithSwaggerUiOAuth(authServer, clientId, clientSecret)` adds a `/swagger` URL to the resource and sets
  `OpenApiOption__OAuth__{ClientId,ClientSecret,AuthorizationUrl,TokenUrl}`, the last two pointing at
  `{authServer}/connect/authorize` and `{authServer}/connect/token`. `Program.cs` keeps the services that log in that
  way in one array, `swaggerUiServices`, and hands the same array to `CreateSwaggerRedirectUris()`, which turns it into
  the JSON array of `AuthMigratorOptions__Clients__0__RedirectUris` - one `https` url per service with
  `/swagger/oauth2-redirect.html` appended - so every Swagger UI is a registered redirect uri of the client it logs
  into. Add a service to one and not the other, and its Swagger login fails with a redirect mismatch.
- Everything that shapes a deployed stack sits behind `if (!builder.ExecutionContext.IsRunMode)` in `Program.cs` and in [Extensions/DockerComposeDeploymentExtensions.cs](Gachnang.Aspire.AppHost/Extensions/DockerComposeDeploymentExtensions.cs), so `aspire run` and F5 never see it: the Docker Compose environment, the fixed host ports, the image tag, the database one-shot and the restart policies. [Deployment](Deployment.md) describes what they produce and [publish-deployment.ps1](publish-deployment.ps1) builds the artifact; the images come from the .NET SDK container publish, so the repository holds no Dockerfiles.

## ServiceDefaults

`AddServiceDefaults()` gives every host:

- OpenTelemetry logs (formatted message + scopes), metrics (`AddMeter("Gachnang")`, ASP.NET Core, HttpClient, runtime,
  process) and traces (application name + `"Gachnang"`, ASP.NET Core, HttpClient, Entity Framework Core), exported over
  OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set.
- Health checks: a `self` check tagged `live`; `MapDefaultEndpoints()` maps `/health` (all checks, including the
  DbContext checks from [Gachnang.Core.Persistence](../Core/Sources/Gachnang.Core.Persistence/README.md)) and `/alive`
  (only the `live` tag).
- `AddServiceDiscovery()` plus default `HttpClient` configuration with `AddStandardResilienceHandler()` and `AddServiceDiscovery()`, so `http://auth-server` style addresses resolve through Aspire. `AddServiceDefaults(configureResilience: false)` leaves the standard handler off that default configuration - what the gateway does, because it builds one named client per proxy destination with its own resilience handler and would otherwise stack two.
- `AddRedisDistributedCache("redis")` when a `redis` connection string is present.

## Adding a service

1. Add the project resource: `builder.AddDotnetProject("x-server", "../../Servers/Gachnang.X.Server/Gachnang.X.Server.csproj")`; no `ProjectReference` in the AppHost is needed.
2. `.WithReference(db).WaitFor(db)` for every database it needs (and Redis if it uses the cache).
3. `server.WithReferenceToGateways(gatewayPublic, ApiAudience.Public, "RouteName", routes)` and the same for `gatewayPrivate` - the name becomes the YARP cluster the gateway routes onto, and `routes` names every prefix of that server the gateway has to route, `{apiAudience}` standing for the audience of the instance.
4. `service.WithSwaggerUiOAuth(authServer, swaggerOAuthClientId, swaggerOAuthClientSecret)` and add it to `swaggerUiServices`, so its Swagger UI can log in - both above the `auth-migrator-runner` registration, which reads that array.
5. Give it an icon with `.WithIconName(...)` if the dashboard needs one; keep the resource name in kebab-case, the
   display name in the project's naming.
6. Put it in `BuiltProjects` (it gets an image and a tag) and, if it runs continuously, in `longRunning` (it gets `restart: unless-stopped`) of [DockerComposeDeploymentExtensions](Gachnang.Aspire.AppHost/Extensions/DockerComposeDeploymentExtensions.cs), and hand it to `WithDockerComposeDeployment` through `DockerComposeDeploymentTargets`; a service in none of them is only in the dev model.

## Caveats

- The `auth-migrator-runner` resource currently does not work in Visual Studio 2026 ([developercommunity 10979648](https://developercommunity.visualstudio.com/t/10979648)). Since `auth-server` waits for the runner, the auth server and every login flow stay down there - the gateways and the urlshortener server still start; `dotnet run` on the AppHost is the reliable path.
- Route names are configuration keys, not display strings: they become the YARP cluster id in the gateway environment and never part of a URL - the URLs are whatever the module documents.
- The published stack has limits a production rollout must close - it is not browser ready, `.env.Production` carries the development parameter values, and compose orders process starts instead of readiness. The full list is [Known limits](Deployment.md#known-limits).
- Project v2 resources have no `aspire run --watch` and no hot reload yet; the coordinated initial build and IDE debugging work. Resources added with the legacy `AddProject` would keep watch, and none is left.
- `WithTags` is experimental in 17.0 and carries a paired `ASPIRERESOURCETRAITS001` suppression in `Program.cs`.
- The dashboard port (`17186`) is per launch profile and shared between developers on one machine - change it in `Properties/launchSettings.json` locally if that collides.
- `AddDatabase` only tells Aspire about a database in development, the compose publisher ships the SQL Server container alone; `AddDatabases` compensates with a `create-databases` one-shot, see [Deployment](Deployment.md#databases).
