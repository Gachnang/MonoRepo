# Gachnang.Gateway.Server

_YARP reverse proxy and OpenAPI aggregator in front of the module servers_

## Introduction

One project, started **twice**: the AppHost registers it as `gateway-server-public` (`Gachnang.Gateway.Server.Public`)
and `gateway-server-private` (`Gachnang.Gateway.Server.Private`). Both instances run the same code and differ only in
the configuration they receive, so a public caller can never reach an endpoint that is mapped for the private audience
- the private routes simply do not exist in the public instance's route table.

The gateway forwards `/api/{audience}/{**catch-all}` to the module server that owns the route and serves the Swagger
UI with the OpenAPI documents collected from those upstreams. It does not authenticate or authorize: tokens are
validated by the module server behind it. The gateway only decides *which* upstream a request reaches.

## How the routes get there

`appsettings.json` contains an empty `"ReverseProxy": { }`. The configuration is injected by the AppHost as
environment variables, through `WithReverseProxyPublic`/`WithReverseProxyPrivate` in
[Orchestrations](../../Orchestrations/README.md):

| Key                                                        | Value                                                      |
| ---------------------------------------------------------- | ---------------------------------------------------------- |
| `ReverseProxy__Clusters__{routeName}__Destinations__{i}__Address` | upstream `https` endpoint, resolved by Aspire service discovery |
| `...__Health`                                              | `{address}/health`                                         |
| `...__OpenApi`                                             | `{address}/openapi` (the document list of that module)     |
| `...__Audience`                                            | `Public` or `Private`                                      |
| `ReverseProxy__Routes__{routeName}_1__ClusterId`           | `{routeName}` - the `_1` is a literal, not the destination index |
| `ReverseProxy__Routes__{routeName}_1__Match__Path`         | `/api/{Public\|Private}/{**catch-all}`                     |

The index numbers the **destination** only; one route per `{routeName}` is enough, so the route key always ends in `_1`.

`Program.ConfigureYarp` binds that section and wires
`AddHttpForwarderWithServiceDiscovery()` plus `AddReverseProxy().LoadFromConfig(section)`
`.AddServiceDiscoveryDestinationResolver().AddOpenApi(section)`. The last call is the gateway's own extension: it
re-binds the section into `ReverseProxyDocumentConfig` (a POCO that adds `Health`, `OpenApi` and `Audience` to a
destination, which YARP itself ignores) and creates one named `HttpClient` `{cluster}_{destination}` per destination
with `AddStandardResilienceHandler()` and `AddServiceDiscovery()` - the same name the aggregation resolves later, so a
destination without a route entry gets no client.

## OpenAPI aggregation

| Route                        | Behaviour                                                              |
| ---------------------------- | ---------------------------------------------------------------------- |
| `GET /openapi/{documentName}` | Fetches that document from every upstream that advertises it, merges them (`CombineOpenApiDocuments`) and rewrites `servers` to the gateway's own `scheme://host`, so "Try it out" calls the gateway instead of the module port. A trailing `.json` is stripped from the name - that is the suffix Swagger UI requests - and the answer is serialized as OpenAPI **3.1**. |
| `GET /swagger`               | Swagger UI (NSwag, `Path` `/swagger`, `DocumentPath` `/openapi/{documentName}.json`). The document list comes from `OpenApiService.GetOpenApiDocumentsAsync`, which asks each destination's `OpenApi` url, keeps only entries whose `ApiAudience` is in the destination's `Audience` (`;`-separated, case-insensitive) and de-duplicates by document name. |

`CombineOpenApiDocuments` merges `paths`, `webhooks`, every `components` collection, `security`, `tags`, `extensions`
and `metadata`. Two limits follow from how it does that, and both are silent:

- Paths are merged with `TryAdd`, so the **first** upstream that reports a path wins and a second module serving the
  same path disappears from the document.
- A failing upstream is only logged (`Failed to load OpenApiDocument ...`) and skipped. When a module server is down,
  its endpoints are simply missing from the merged document - an empty Swagger tab is not a gateway error.

Nothing is cached: `AddMemoryCache()` is registered and `IMemoryCache` is injected into `OpenApiService`, but no call
reads or writes it, so every `/openapi/{documentName}` and every `/swagger` document list goes to all upstreams again.

Startup throws `Swagger OAuth Client ID is not configured.` (and the same for the secret) when
`OpenApiOption__OAuth__ClientId`/`ClientSecret` are missing, so the gateway cannot come up with a broken Swagger UI.

## Configuration

| Key                          | Used for                                                  |
| ---------------------------- | --------------------------------------------------------- |
| `ReverseProxy:*`             | routes, clusters, destinations (see table above)          |
| `OpenApiOption:OAuth:*`      | Swagger UI OAuth client. The gateway reads only `ClientId`, `ClientSecret`, `AppName` and `UsePkceWithAuthorizationCodeGrant`. `AuthorizationUrl`/`TokenUrl` are set by the AppHost and exist on the option type but are **not** passed to the client - the URLs Swagger uses come from the security scheme of the merged document. `OpenApiOption:Document:Title`/`Description` are read by nothing in the repository - not here and not in the module servers. |
| `ConnectionStrings:*`        | none, the gateway has no database                         |

Tracing is limited to `AddOpenTelemetry().WithTracing(t => t.AddSource("Yarp.ReverseProxy"))`, everything else
(telemetry, exporters, `/health`, `/alive`) comes from `AddServiceDefaults()`/`MapDefaultEndpoints()` in
[Gachnang.Aspire.ServiceDefaults](../../Orchestrations/README.md).

## Adding a module route

Nothing to change in this project. In the AppHost, one line registers the module in both gateway instances:

```csharp
WithReferenceToGateways(urlshortenerServer, "UrlShortner"); // routeName, index handled by the counter
```

which calls `WithReverseProxyPublic` on the public gateway and `WithReverseProxyPrivate` on the private one.

## Used by

Started by [Gachnang.Aspire.AppHost](../../Orchestrations/README.md) only - and that is the one project that references
it (`AddProject<T>` needs the compile-time `ProjectReference`). No module or client builds against it. The module
`ApiClient` projects point at a gateway instance - hard-coded to `https://localhost:8000`, the port of the
`Gachnang.Gateway.Server.Private` launch profile, which is the address to override when a client runs outside the
developer machine.
