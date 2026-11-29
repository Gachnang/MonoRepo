# Gachnang.UrlShortener.Server

_Host process that serves the UrlShortener module_

## Introduction

This is a module host: it contains no logic, only the wiring that turns the
[Gachnang.UrlShortener](../../Modules/Gachnang.UrlShortener/README.md) layers into an ASP.NET Core application. Adding
a module means adding a project like this one, not extending the others.

```csharp
builder.AddServiceDefaults();

builder.Services.AddGachnangUrlShortenerApi();
builder.Services.AddGachnangUrlShortenerApplication();
builder.Services.AddGachnangUrlShortenerPersistence();

WebApplication app = builder.Build();
app.MapDefaultEndpoints();
app.UseGachnangUrlShortenerApi();
app.Run();
```

Everything else in the file is `Program` boilerplate; the project itself is `Microsoft.NET.Sdk.Web` with
`Server.props` (server GC, concurrent GC, Docker defaults).

## What each registration brings

| Call                                       | Brings                                                        |
| ------------------------------------------ | ------------------------------------------------------------- |
| `AddGachnangUrlShortenerApi()`             | `AddGachnangCoreApi()` with the default audiences `[Public, Private]` and versions `[v1]`, `AddRefitEndpoints()` from the generated endpoint classes, and the module's private `UrlShortenerJsonSerializerContextPrivate` appended to both `JsonSerializerOptions` and `JsonOptions` |
| `AddGachnangUrlShortenerApplication()`     | core application services (cache), the private contracts, the Auth public ApiClient, `ShortUrlMeter` (singleton), `ShortUrlService` for `IShortUrlServicePublic` and `IShortUrlServicePrivate` (scoped). The `ShortUrlValidator` comes with the contracts registration, not from here |
| `AddGachnangUrlShortenerPersistence()`     | `AddGachnangDbContextPool<UrlShortenerDbContext>` on SQL Server, `IUrlShortenerUnitOfWork` (scoped) |
| `UseGachnangUrlShortenerApi()`             | `UseGachnangCoreApi()` (CORS, auth, audience middleware, localization, OpenAPI, Swagger UI, problem details) then `UseEndpoints(MapGachnangUrlShortenerApi)` which maps the hand-written redirect and the generated endpoints |

See [Gachnang.Core.Api](../../Core/Sources/Gachnang.Core.Api/README.md) for the pipeline order and
[Gachnang.Core.Persistence](../../Core/Sources/Gachnang.Core.Persistence/README.md) for what the context pool sets up.

## Routes

| Route                                       | Purpose                                            |
| ------------------------------------------- | -------------------------------------------------- |
| `/api/{apiAudience:apiAudience}/url-shortener/short-urls...` | the generated endpoints of `IShortUrlServicePublic` / `IShortUrlServicePrivate` |
| `GET /s/{shortenedUrl}`                     | redirect to the long url, mapped by hand because it is not under `/api` |
| `GET /openapi`, `GET /openapi/{documentName}.json`, `/swagger` | documents and Swagger UI (`UseGachnangCoreApi`) |
| `/health`, `/alive`                         | health probes from `AddServiceDefaults()`          |

## Configuration

| Key                                   | Default | Notes                                                     |
| ------------------------------------- | ------- | --------------------------------------------------------- |
| `ConnectionStrings:UrlShortenerDbContext` | none | required, `AddGachnangUrlShortenerPersistence` throws `Connection string 'UrlShortenerDbContext' not found.` |
| `DbContextMigrationOption:MigrateOnStartup` | `true` | applies the module's EF migrations at startup; history table `__MigrationsHistory` in schema `UrlShortener` |
| `OpenApiOption:*`                     | see Core.Api | Swagger UI OAuth client, required for `/swagger`        |
| `Logging:LogLevel:*`                  | `Information`, `Gachnang: Debug` | appsettings sets `Microsoft.AspNetCore` and `HttpLogging` levels |

The AppHost supplies the connection string, the OAuth parameters and the OTLP endpoint; the port it maps is dynamic,
the local launch profile uses `https://localhost:8020`.

## Running it

Normally the AppHost starts it as the resource `urlshortener-server` after `UrlShortenerDbContext` is ready, and
requests arrive through the gateway (route name `UrlShortener`). To start it alone:

```powershell
dotnet run --project Servers/Gachnang.UrlShortener.Server
```

A reachable SQL Server and a matching `ConnectionStrings__UrlShortenerDbContext` are required; without the AppHost the
gateway is not in front, so call the module port directly.

## Adding another module host

1. New `Microsoft.NET.Sdk.Web` project under `Servers/` importing `../../Server.props`.
2. `Program.cs` as above: `AddServiceDefaults()`, then `Add{Module}Api()`, `Add{Module}Application()`,
   `Add{Module}Persistence()`, `MapDefaultEndpoints()`, `Use{Module}Api()`.
3. In the AppHost: `builder.AddDotnetProject("{module}-server", "../../Servers/Gachnang_{Module}_Server/Gachnang_{Module}_Server.csproj")` with `.WithReference(db).WaitFor(db)`, then `server.WithReferenceToGateways(gatewayPublic, gatewayPrivate, "{RouteName}")`, `server.WithSwaggerUiOAuth(authServer, swaggerOAuthClientId, swaggerOAuthClientSecret)` and the service added to `swaggerUiServices` - see [Orchestrations](../../Orchestrations/README.md#adding-a-service).

## Used by

[Gachnang.Aspire.AppHost](../../Orchestrations/README.md) as the resource `urlshortener-server`.
