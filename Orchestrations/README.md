# Orchestrations

_Aspire app host that starts the whole stack, plus the shared host defaults_

## Introduction

`Orchestrations/Gachnang.Aspire/` holds two projects:

| Project                                                       | Role                                            |
| ------------------------------------------------------------- | ----------------------------------------------- |
| [Gachnang.Aspire.AppHost](Gachnang.Aspire/Gachnang.Aspire.AppHost) | starts containers and every service, wires connection strings, gateway routes and OAuth parameters. `Aspire.AppHost.Sdk/13.6.5`; the whole orchestration is `Program.cs`, `ConfigurationConsts.cs` and the two classes in `Extensions/` |
| [Gachnang.Aspire.ServiceDefaults](Gachnang.Aspire/Gachnang.Aspire.ServiceDefaults) | the shared host configuration each service gets through `builder.AddServiceDefaults()`; `IsAspireSharedProject` |

`Orchestrations/Gachnang.Aspire/aspire.config.json` (`appHost.path`) and
`Orchestrations/Gachnang.Aspire/.aspire/settings.json` (`appHostPath`) point the Aspire CLI and Visual Studio at the
AppHost project, so `aspire run` and F5 find it without an argument.

## Starting the stack

Prerequisites: a .NET SDK satisfying `global.json` (`10.0.203`, `rollForward: latestMinor`) and a running Docker
engine - Redis and SQL Server are containers. No Aspire workload is needed, version 13 ships as an SDK package.

```powershell
dotnet build Gachnang.slnx -m:2
dotnet run --project Orchestrations/Gachnang.Aspire/Gachnang.Aspire.AppHost
```

`aspire run` (foreground) or `aspire start` (detached, inspect with `aspire ps` / `aspire logs`, stop with `aspire stop`)
do the same from `Orchestrations/Gachnang.Aspire/` and add nothing the `dotnet run` path lacks - the Aspire CLI is a
separate installation, `dotnet run` works without it.

The dashboard opens at `https://localhost:17186` (the `https` launch profile; the OTLP endpoint is
`https://localhost:21030` and Microsoft's telemetry opt-out is on). Service ports under the dashboard are dynamic -
open the service links from the dashboard rather than hard-coding them. The launch profiles of the individual
services (`Servers/*/Properties/launchSettings.json`) are what makes the fixed local ports work when running a service
alone: gateway private `8000`, gateway public `8005`, auth `8010`, urlshortener `8020`.

## Resources

| Resource                | Kind                                     | Notes                                                     |
| ----------------------- | ---------------------------------------- | --------------------------------------------------------- |
| `Redis`                 | container `Gachnang.Aspire.Redis`        | `AddRedis("Redis", 6000, secret RedisPassword)`, `ContainerLifetime.Persistent`, data volume `Gachnang.Aspire.Redis.DataVolume`, published as connection string, extra `WithClearCacheCommand()`; only `auth-server` references it, under the connection-string name `redis` (`.WithReference(redisServer, "redis")`) |
| `Sql`                   | container `Gachnang.Aspire.Sql`          | `AddSqlServer(secret SqlPassword, 6001)`, persistent, `ACCEPT_EULA=Y`, `MSSQL_COLLATION=SQL_Latin1_General_CP1_CI_AS` |
| `AuthDbContext`         | database `Gachnang`                      | the Auth module schema                                    |
| `UrlShortenerDbContext` | database `Gachnang`                      | same database, separate schema `UrlShortener`              |
| `Hangfire`              | database `Gachnang.Hangfire`             | job storage for the scheduler                              |
| `gateway-server-public` | `Gachnang.Gateway.Server`, launch profile `Gachnang.Gateway.Server.Public` | see [gateway](../Servers/Gachnang.Gateway.Server/README.md) |
| `gateway-server-private` | same csproj, launch profile `Gachnang.Gateway.Server.Private` | second instance of one project, private audience routes   |
| `auth-server`           | project `Gachnang.Auth.Server`           | waits for `AuthDbContext`, `Hangfire` and `Redis`; route name `Auth` |
| `auth-migrator-runner`  | project `Gachnang.Auth.Migrator.Runner`  | waits for `AuthDbContext`; runs the Auth data migrations and exits |
| `urlshortener-server`   | project `Gachnang.UrlShortener.Server`   | waits for `UrlShortenerDbContext`; route name `UrlShortner` |

Containers get `TZ=Europe/Zurich`. Both infrastructure containers publish their port as `port + BindPortOffset` on
localhost (`RedisPort 6000` -> `7000`, `SqlPort 6001` -> `7001`), which is why
[ConfigurationConsts](Gachnang.Aspire/Gachnang.Aspire.AppHost/ConfigurationConsts.cs) exists - tools outside Aspire
(SSMS, `redis-cli`) can connect on those fixed ports while services keep using the Aspire-provided connection strings.

## Parameters

`appsettings.json` of the AppHost carries development values for `SqlPassword`, `RedisPassword`, `SwaggerOAuthClientId`,
`SwaggerOAuthClientSecret`, `ServiceAccountAuthMigratorEmail` and `ServiceAccountAuthMigratorPassword`. All of them
except `SwaggerOAuthClientId` are declared with `builder.AddParameter(name, secret: true)`, which marks the value as a
secret and reads it from configuration - `Parameters:*` here, or the AppHost's user-secrets
(`FD54196E-7F43-4C71-904D-4105EFE3A60E`) to keep a real value off disk. Everything in that file is
local-development material.

## Gateway and Swagger wiring

The services contain no gateway or OAuth knowledge; [Extensions/ResourceBuilderExtensions.cs](Gachnang.Aspire/Gachnang.Aspire.AppHost/Extensions/ResourceBuilderExtensions.cs)
injects it from the outside:

- `WithReferenceToGateways(project, gatewayPublic, gatewayPrivate, index, routeName, endpointName?)` registers the
  service as a destination in both gateway instances and, through `WithReverseProxyPublic` / `WithReverseProxyPrivate`,
  writes the YARP configuration into the gateway environment:
  `ReverseProxy__Clusters__{routeName}__Destinations__{index}__{Address,Health,OpenApi,Audience}` (health at
  `{address}/health`, document list at `{address}/openapi`, audience from `ApiAudience.ToStringFast()`) and
  `ReverseProxy__Routes__{routeName}_1__{ClusterId, Match__Path}` with
  `Match__Path = /api/{audience}/{**catch-all}`. The gateways' own `appsettings.json` therefore stays empty.
  `Program.cs` wraps this in a local function of the same name that keeps the destination index and calls it once per
  module.
- `WithEnvironmentSwaggerUi(project, authServer, clientId, clientSecret, endpointNameProject?, endpointNameAuthServer?)`
  adds a `/swagger` URL to the resource and sets `OpenApiOption__OAuth__{ClientId,ClientSecret,AuthorizationUrl,
  TokenUrl}`, the last two pointing at `{authServer}/connect/authorize` and `{authServer}/connect/token`. It returns the
  project's `https` `EndpointReference`, which `Program.cs` appends to `redirectUrisSwagger`; the migrator registration
  turns that list into `AuthMigratorOptions__Clients__0__RedirectUris` - one entry per service, each with
  `/swagger/oauth2-redirect.html` appended - so every Swagger UI is a registered redirect uri of the client it logs
  into. Add a service, forget the call, and its Swagger login fails with a redirect mismatch.
- `PublishAsDockerFile<T>` exists for publishing a resource from a Dockerfile; no Aspire resource uses it today. The
  hosts do have Dockerfiles (`Servers/Gachnang.Gateway.Server`, `Servers/Gachnang.UrlShortener.Server`,
  `Servers/Gachnang.Auth.Migrator.Runner`, `Clients/Auth/Sources/Gachnang.Auth.Server`) for their own image builds,
  which are independent of the Aspire publish path.

`AddDockerComposeEnvironment("compose")` generates a compose file in publish mode, and `ConfigureComposeFile` removes
the Redis and SQL services and volumes from it, because Aspire creates and owns those containers itself.

## ServiceDefaults

`AddServiceDefaults()` gives every host:

- OpenTelemetry logs (formatted message + scopes), metrics (`AddMeter("Gachnang")`, ASP.NET Core, HttpClient, runtime,
  process) and traces (application name + `"Gachnang"`, ASP.NET Core, HttpClient, Entity Framework Core), exported over
  OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set.
- Health checks: a `self` check tagged `live`; `MapDefaultEndpoints()` maps `/health` (all checks, including the
  DbContext checks from [Gachnang.Core.Persistence](../Core/Sources/Gachnang.Core.Persistence/README.md)) and `/alive`
  (only the `live` tag).
- `AddServiceDiscovery()` plus default `HttpClient` configuration with `AddStandardResilienceHandler()` and
  `AddServiceDiscovery()`, so `http://auth-server` style addresses resolve through Aspire.
- `AddRedisDistributedCache("redis")` when a `redis` connection string is present.

## Adding a service

1. Add the project resource: `builder.AddProject<Projects.Gachnang_X_Server>("x-server")`.
2. `.WithReference(db).WaitFor(db)` for every database it needs (and Redis if it uses the cache).
3. `WithReferenceToGateways(server, "RouteName")` - the name becomes the YARP cluster and route prefix.
4. `WithEnvironmentSwaggerUi(server)` so its Swagger UI can log in.
5. Give it an icon with `.WithIconName(...)` if the dashboard needs one; keep the resource name in kebab-case, the
   display name in the project's naming.

## Caveats

- The `auth-migrator-runner` registration carries a note that it currently does not work in Visual Studio 2026
  ([developercommunity 10979648](https://developercommunity.visualstudio.com/t/10979648)); `dotnet run` on the AppHost
  is the reliable path.
- Route names are configuration keys, not display strings: `UrlShortner` is spelled that way in the code and therefore
  in the URL namespace; renaming it changes the public routes of the module.
- The redirect-uri list is read when the `auth-migrator-runner` registration runs, and `urlshortener-server` registers
  its Swagger UI after that line - so the Swagger client the migrator creates does not know the UrlShortener redirect
  uri. Register a new service's `WithEnvironmentSwaggerUi(...)` above the migrator, or its Swagger login hits a
  redirect mismatch.
- The dashboard port (`17186`/`15105`) is per launch profile and shared between developers on one machine - change it
  in `Properties/launchSettings.json` locally if that collides.
