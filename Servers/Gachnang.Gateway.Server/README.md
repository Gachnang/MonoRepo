# Gachnang.Gateway.Server

_YARP reverse proxy and OpenAPI aggregator in front of the module servers_

## Introduction

One project, started **twice**: the AppHost registers it as `gateway-server-public` (`Gachnang.Gateway.Server.Public`)
and `gateway-server-private` (`Gachnang.Gateway.Server.Private`). Both instances run the same code and differ only in
the configuration they receive, so a public caller can never reach an endpoint that is mapped for the private audience
- the private routes simply do not exist in the public instance's route table.

The gateway forwards every request to the module server that owns the path and serves the Swagger UI with the OpenAPI documents collected from those upstreams. It does not authenticate or authorize: tokens are validated by the module server behind it. The gateway only decides *which* upstream a request reaches, and it decides that from the route patterns the deployment configures: the OpenAPI documents of an upstream are read to warn about a path no route covers, never to route one.

## How the routes get there

`appsettings.json` contains an empty `"ReverseProxy": { }`. The AppHost injects the clusters and their destinations as environment variables, through `WithReferenceToGateways` in [Orchestrations](../../Orchestrations/README.md):

| Key                                                        | Value                                                      |
| ---------------------------------------------------------- | ---------------------------------------------------------- |
| `ReverseProxy__Clusters__{routeName}__Destinations__{serviceName}__Address` | upstream endpoint, resolved by Aspire service discovery |
| `...__Health`                                              | `{address}/health`                                         |
| `...__OpenApi`                                             | `{address}/openapi` (the document list of that module)     |
| `...__Audience`                                            | `Public`, `Private`, or both `;`-separated                 |
| `...__Routes`                                               | `;`-separated route patterns of that destination - together they are the route table |

A destination is keyed by the resource name of its service, an identifier and nothing else. There is no `ReverseProxy__Routes__*`: the route table of the proxy is exactly what the `Routes` of the destinations name, applied by [RouteTable](Routing/RouteTable.cs) while the proxy gets registered, so the gateway has its routes before it answers anything and reads no document to route anything. A pattern is used exactly as written, the audience inside it included - the AppHost replaces `{apiAudience}` with the audience of the gateway it writes the destination for, so a public instance only ever gets `/api/public/...` patterns and the audience split is enforced by the route table itself.

A pattern YARP would reject is skipped on its own with `Pattern '...' of cluster '...' is no valid route template and got skipped`: a rejected pattern invalidates the whole configuration handed to the proxy with it, so skipping it is what keeps the other routes up. A pattern on a path the gateway answers itself (`/health`, `/alive`, `/swagger`, `/openapi`) is skipped with an error - the request would match the endpoint of the gateway and the route at once, and an ambiguous match fails every request to that path, the health probe of the gateway included. Two clusters that claim one pattern: the one whose key sorts first keeps it, the other logs the skip.

| Situation                                  | Behaviour                                                     |
| ------------------------------------------ | ------------------------------------------------------------- |
| Path a configured pattern covers           | forwarded to the cluster of that pattern                      |
| Path no configured pattern covers          | `404` from the gateway with an empty body, never forwarded    |
| New endpoint under a routed prefix         | routed from the first request, no wait and no refresh         |
| Pattern YARP rejects                       | skipped with a log line, every other route keeps working      |
| Pattern on a path the gateway serves itself | skipped with an error, the endpoint of the gateway answers it |
| Same pattern in two clusters               | first cluster by cluster key wins, the other logs `Path '...' of cluster '...' is already served by cluster '...' and got skipped.` - the same rule as the merged documents |
| Destination unreachable or still starting  | still routed: routes come from the configuration, only the validation waits - see [Route validation](#route-validation) |

## Route validation

The [validator](Routing/OpenApiRouteValidator.cs) is the only reader of documents on the routing side, and it warns instead of routing. Per destination it reads the document list, keeps the entries whose `apiAudience` the destination's `Audience` names, and reports every path those documents name that no route of that cluster covers, grouped by the pattern that would cover them: `No route of cluster '{Cluster}' covers these documented paths of destination '{Destination}': <paths>. Name '<pattern>' in the Routes of the destination.` A path a route of another cluster does cover is named with that cluster - the request is answered, only by the wrong upstream.

Covered means: every segment of the pattern is the same literal as the segment of the path or a wildcard, and the pattern ends with a `{**catch-all}` or ends where the path ends - `/api/public/auth/users` covers that path alone, not the paths behind it. A parameter on either side answers any segment; both sides are templates.

A destination that answers nothing is read again after 2 s, the wait doubling up to a cap of 5 min, until its list and one of its documents have been read once: a service that stays down for an hour costs twelve requests. A destination with no `OpenApi` url, and one whose list names no document of this gateway's audience, log that they stay unvalidated and are never asked again. The service stops when every destination has answered once.

What the validator finds changes no route: it is the safety net for a wrong configuration, and the pattern it prints is what belongs in the `routes:` of the AppHost call.

`Program.ConfigureYarp` wires `AddHttpForwarderWithServiceDiscovery()` plus `AddReverseProxy().AddServiceDiscoveryDestinationResolver().AddOpenApi(section).AddOpenApiRoutes()`. `AddOpenApi` is the gateway's own extension: it re-binds the section into `ReverseProxyDocumentConfig` (a POCO that adds `Health`, `OpenApi`, `Audience` and `Routes` to a destination, which YARP itself ignores) and creates one named `HttpClient` `{cluster}_{destination}` per destination with `AddStandardResilienceHandler()` (9 s total, 8 s per attempt, so the retry budget stays inside the timeout), `AddServiceDiscovery()` and a 10 s `Timeout` - the same name the aggregation resolves later, so a destination without an entry gets no client. `AddOpenApiRoutes` registers the `InMemoryConfigProvider` YARP reads its configuration from - routes and clusters already in it - and starts the validator. Of a destination only `Address` and `Health` reach YARP: `OpenApi`, `Audience` and `Routes` are for the gateway, and a cluster setting besides those two - a load balancing policy, an active health probe - is ignored, not failed on.

## OpenAPI aggregation

| Route                        | Behaviour                                                              |
| ---------------------------- | ---------------------------------------------------------------------- |
| `GET /openapi/{documentName}` | Fetches that document from every upstream that advertises it, merges them (`CombineOpenApiDocuments`) and rewrites `servers` to the gateway's own `scheme://host`, so "Try it out" calls the gateway instead of the module port. A trailing `.json` is stripped from the name - that is the suffix Swagger UI requests - and the answer is serialized as OpenAPI **3.1**. |
| `GET /swagger`               | Swagger UI (NSwag, `Path` `/swagger`, `DocumentPath` `/openapi/{documentName}.json`). The document list comes from `OpenApiService.GetOpenApiDocumentsAsync`, which asks each destination's `OpenApi` url, keeps only entries whose `ApiAudience` is in the destination's `Audience` (`;`-separated, case-insensitive) and de-duplicates by document name. |

`CombineOpenApiDocuments` merges `paths`, `webhooks`, every `components` collection, `security`, `tags`, `extensions`
and `metadata`. Two limits follow from how it does that, and both are silent:

- Paths are merged with `TryAdd`, so the **first** upstream that reports a path wins and a second module serving the
  same path disappears from the document.
- A failing upstream is only logged at debug (`Failed to load OpenApiDocument ...`) and skipped. When a module server is down,
  its endpoints are simply missing from the merged document - an empty Swagger tab is not a gateway error.

The document list of a destination and the bytes of a document are held for 2 minutes in the `IMemoryCache` of `OpenApiService`, so opening the Swagger UI again does not ask every upstream again. A read that failed is never cached, only the bytes are shared and a document is parsed per use. A stale entry costs a stale page and can never cost a route: the routes come from the configuration.

Startup throws `Swagger OAuth Client ID is not configured.` (and the same for the secret) when
`OpenApiOption__OAuth__ClientId`/`ClientSecret` are missing, so the gateway cannot come up with a broken Swagger UI.

## Configuration

| Key                          | Used for                                                  |
| ---------------------------- | --------------------------------------------------------- |
| `ReverseProxy:*`             | clusters, destinations and the `Routes` of every destination - they are the whole route table; `ReverseProxy:Routes` is read by nothing |
| `OpenApiOption:OAuth:*`      | Swagger UI OAuth client. The gateway reads only `ClientId`, `ClientSecret`, `AppName` and `UsePkceWithAuthorizationCodeGrant`. `AuthorizationUrl`/`TokenUrl` are set by the AppHost and exist on the option type but are **not** passed to the client - the URLs Swagger uses come from the security scheme of the merged document. `OpenApiOption:Document:Title`/`Description` are not read here - the module servers' `DocumentInfoTransformer` writes them into the info of their own documents. |
| `ConnectionStrings:*`        | none, the gateway has no database                         |

Tracing is limited to `AddOpenTelemetry().WithTracing(t => t.AddSource("Yarp.ReverseProxy"))`, everything else (telemetry, exporters, `/health`, `/alive`) comes from `AddServiceDefaults(configureResilience: false)`/`MapDefaultEndpoints()` in [Gachnang.Aspire.ServiceDefaults](../../Orchestrations/README.md) - the resilience handler stays off the default `HttpClient` because `AddOpenApi` gives every destination named client its own.

## Adding a module

Nothing to change in this project, and in the AppHost one call per gateway instance registers the module:

```csharp
IReadOnlyList<string> urlShortenerServerRoutes = ["/s/{**catch-all}", "/api/{apiAudience}/url-shortener/{**catch-all}"];
urlshortenerServer.WithReferenceToGateways(gatewayPublic, ApiAudience.Public, "UrlShortener", urlShortenerServerRoutes);
urlshortenerServer.WithReferenceToGateways(gatewayPrivate, ApiAudience.Private, "UrlShortener", urlShortenerServerRoutes);
```

which writes the destination into that gateway with that audience, keyed by the resource name of the service, with `{apiAudience}` in every pattern replaced by the audience of the gateway the line writes to.

Every prefix the module wants the gateway to expose MUST stand in that list - nothing is derived from the documents, and a prefix that is missing is not routed. The validator names each undocumented prefix with the pattern to add, the audience segment left as `{apiAudience}` because the configuration holds one list for both instances, and the merged document of the module shows the paths behind it: the auth server lists `/connect/{**catch-all}` and `/.well-known/{**catch-all}` for what OpenIddict answers itself without documenting it.

## Used by

Started by [Gachnang.Aspire.AppHost](../../Orchestrations/README.md) only, as a project v2 resource added by csproj path - the AppHost holds no `ProjectReference` to this gateway. No module or client builds against it. The module `ApiClient` projects point at a gateway instance - hard-coded to `https://localhost:8000`, the port of the `Gachnang.Gateway.Server.Private` launch profile, which is the address to override when a client runs outside the developer machine.
