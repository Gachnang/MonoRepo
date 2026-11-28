# Gachnang.Gateway.Server

_YARP reverse proxy and OpenAPI aggregator in front of the module servers_

## Introduction

One project, started **twice**: the AppHost registers it as `gateway-server-public` (`Gachnang.Gateway.Server.Public`)
and `gateway-server-private` (`Gachnang.Gateway.Server.Private`). Both instances run the same code and differ only in
the configuration they receive, so a public caller can never reach an endpoint that is mapped for the private audience
- the private routes simply do not exist in the public instance's route table.

The gateway forwards every request to the module server that owns the path and serves the Swagger UI with the OpenAPI documents collected from those upstreams. It does not authenticate or authorize: tokens are validated by the module server behind it. The gateway only decides *which* upstream a request reaches, and it reads the paths of that upstream from the upstream's own OpenAPI documents - neither the AppHost nor this project knows a single module path.

## How the routes get there

`appsettings.json` contains an empty `"ReverseProxy": { }`. The AppHost injects the clusters and their destinations as environment variables, through `WithReferenceToGateways` in [Orchestrations](../../Orchestrations/README.md):

| Key                                                        | Value                                                      |
| ---------------------------------------------------------- | ---------------------------------------------------------- |
| `ReverseProxy__Clusters__{routeName}__Destinations__{serviceName}__Address` | upstream endpoint, resolved by Aspire service discovery |
| `...__Health`                                              | `{address}/health`                                         |
| `...__OpenApi`                                             | `{address}/openapi` (the document list of that module)     |
| `...__Audience`                                            | `Public`, `Private`, or both `;`-separated                 |
| `...__Routes`                                               | optional `;`-separated route patterns no document of that destination shows |

A destination is keyed by the resource name of its service, an identifier and nothing else. There is no `ReverseProxy__Routes__*`: the [refresh service](Routing/OpenApiRouteRefreshService.cs) asks every destination for its document list, keeps the documents whose `apiAudience` the destination's `Audience` names, and turns every path of those documents into a route onto that cluster. A module documents its paths with the audience already filled in (`/api/public/v1/shortener/short-urls/{shortUrlId}`), so a public instance only ever builds `/api/public/...` routes and the audience split is enforced by the route table itself. The OpenIddict `/connect/authorize` and `/connect/token` of the auth server are documented and therefore routed like any other path.

One **module prefix** gets an additional `{**catch-all}` route onto the same cluster, so an endpoint that is not documented is still reachable under the prefix of its module. The prefix is the path up to the module segment (`/api/{audience}/{version}/{module}`) and is claimed only when two conditions hold: the path starts with the api base route and names at least `api` and the module, and the cluster documents exactly one such prefix. Nothing else is ever claimed, because every shorter prefix covers paths that are not the module's: `/api` alone would hand the whole api to one cluster, and `/s/{shortenedUrl}` of the UrlShortener - outside the api base route, so routed by its documented path - would hand `/s` to it. A path or a cluster that gets no catch-all is named in the log with the place that takes it: the `Routes` of its destination. The concrete route wins over the catch-all.

A pattern YARP would reject is skipped on its own with `Pattern '...' of cluster '...' is no valid route template and got skipped`; one broken path cannot take the routes of the other clusters down, because a rejected pattern invalidates the whole configuration handed to the proxy with it.

A path no document names gets a route only from the `Routes` of its destination, used exactly as written - so the audience inside such a pattern is the caller's job, and it gets no catch-all of its own. The AppHost does that for the one path the auth server does not document: OpenIddict answers `/.well-known/openid-configuration` itself, so without that pattern the discovery url is a `404` of the gateway.

A documented path is **dropped** when the gateway answers that path itself (`/health`, `/alive`, `/swagger`, `/openapi`): a proxy route on one of them would match the same request as the endpoint of the gateway, and an ambiguous match fails every request to it - the health probe of the gateway included.

| Situation                                 | Behaviour                                                   |
| ----------------------------------------- | ----------------------------------------------------------- |
| New endpoint under a known prefix         | routed immediately by the catch-all of that prefix          |
| New endpoint with a new prefix            | routed after the next refresh, which runs every 10 s, only when the prefix is the api module prefix of a cluster that documents no other |
| Documented path outside the api base route | routed by that path alone, no catch-all; the log names it so a destination can take the prefix in its `Routes` |
| Cluster whose paths name two modules      | no catch-all for either; the log names the prefixes, the `Routes` of a destination can name them |
| Pattern YARP rejects                      | skipped with a log line, every other route keeps working    |
| Destination unreachable or still starting | its cluster keeps the routes of the last readable document  |
| Cluster configured, nothing readable from it yet | its cluster gets the patterns of its `Routes` and nothing else |
| Same path in two clusters                 | first cluster by cluster key wins, the other logs `Path '...' of cluster '...' is already served by cluster '...' and got skipped.` - the same rule as the merged documents |
| Path outside every documented prefix      | `404` from the gateway with an empty body, never forwarded, unless a destination of that cluster names it in `Routes` - among them the `/openapi` document-list url of a module, which no module documents and no destination names |
| Documented path the gateway serves itself | dropped, the endpoint of the gateway answers it              |

A cold gateway has no routes at all until its first refresh completes, so it answers `404` for a few seconds while its upstreams boot - see [Deployment](../../Orchestrations/Deployment.md#known-limits).

`Program.ConfigureYarp` wires `AddHttpForwarderWithServiceDiscovery()` plus `AddReverseProxy().AddServiceDiscoveryDestinationResolver().AddOpenApi(section).AddOpenApiRoutes()`. `AddOpenApi` is the gateway's own extension: it re-binds the section into `ReverseProxyDocumentConfig` (a POCO that adds `Health`, `OpenApi`, `Audience` and `Routes` to a destination, which YARP itself ignores) and creates one named `HttpClient` `{cluster}_{destination}` per destination with `AddStandardResilienceHandler()` (9 s total, 8 s per attempt, so the retry budget stays inside the timeout), `AddServiceDiscovery()` and a 10 s `Timeout` - the same name the aggregation resolves later, so a destination without an entry gets no client. `AddOpenApiRoutes` registers the empty `InMemoryConfigProvider` YARP reads its configuration from and starts the refresh service that fills it. Of a destination only `Address` and `Health` reach YARP: `OpenApi`, `Audience` and `Routes` are for the gateway, and a cluster setting besides those two - a load balancing policy, an active health probe - is ignored, not failed on.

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

Nothing is cached on the request path: `AddMemoryCache()` is registered and `IMemoryCache` is injected into `OpenApiService`, but no call reads or writes it, so every `/openapi/{documentName}` and every `/swagger` document list goes to all upstreams again. The route refresh does cache: it still downloads every document of every upstream every 10 s, but the paths of each document url are held against the hash of the bytes they were read from, so an unchanged document is never parsed - the steady-state cost of the refresh is one request per document, not a parse per document, and a changed document is still picked up by the next refresh.

Startup throws `Swagger OAuth Client ID is not configured.` (and the same for the secret) when
`OpenApiOption__OAuth__ClientId`/`ClientSecret` are missing, so the gateway cannot come up with a broken Swagger UI.

## Configuration

| Key                          | Used for                                                  |
| ---------------------------- | --------------------------------------------------------- |
| `ReverseProxy:*`             | clusters and destinations (see table above); routes are read from the documents and from `Destinations:*:Routes`, never from `ReverseProxy:Routes`, which nothing reads |
| `OpenApiOption:OAuth:*`      | Swagger UI OAuth client. The gateway reads only `ClientId`, `ClientSecret`, `AppName` and `UsePkceWithAuthorizationCodeGrant`. `AuthorizationUrl`/`TokenUrl` are set by the AppHost and exist on the option type but are **not** passed to the client - the URLs Swagger uses come from the security scheme of the merged document. `OpenApiOption:Document:Title`/`Description` are read by nothing in the repository - not here and not in the module servers. |
| `ConnectionStrings:*`        | none, the gateway has no database                         |

Tracing is limited to `AddOpenTelemetry().WithTracing(t => t.AddSource("Yarp.ReverseProxy"))`, everything else (telemetry, exporters, `/health`, `/alive`) comes from `AddServiceDefaults(configureResilience: false)`/`MapDefaultEndpoints()` in [Gachnang.Aspire.ServiceDefaults](../../Orchestrations/README.md) - the resilience handler stays off the default `HttpClient` because `AddOpenApi` gives every destination named client its own.

## Adding a module

Nothing to change in this project, and in the AppHost one line registers the module in both gateway instances:

```csharp
urlshortenerServer.WithReferenceToGateways(gatewayPublic, gatewayPrivate, "UrlShortener");
```

which writes the destination into the public gateway with the `Public` audience and into the private one with `Private`, keyed by the resource name of the service. The module itself has to document at least one path of every prefix it wants the gateway to expose - a prefix no OpenAPI document of that module shows is not routed, and only `/api/{audience}/{version}/{module}` gets one automatically. Everything else is written by hand into the optional argument, which reaches both instances: `authServer.WithReferenceToGateways(gatewayPublic, gatewayPrivate, "Auth", routes: ["/.well-known/{**catch-all}"])` for the discovery endpoint OpenIddict answers itself without documenting it.

## Used by

Started by [Gachnang.Aspire.AppHost](../../Orchestrations/README.md) only, as a project v2 resource added by csproj path - the AppHost holds no `ProjectReference` to this gateway. No module or client builds against it. The module `ApiClient` projects point at a gateway instance - hard-coded to `https://localhost:8000`, the port of the `Gachnang.Gateway.Server.Private` launch profile, which is the address to override when a client runs outside the developer machine.
