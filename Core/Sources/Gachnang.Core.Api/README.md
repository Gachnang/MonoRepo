# Gachnang.Core.Api

_The HTTP layer every module API stands on: audiences, versions, OpenAPI documents and the problem-to-response mapping._

This project turns the contract of [Gachnang.Core.Application.Contract](../Gachnang.Core.Application.Contract/README.md)
into running endpoints. It is referenced by every module's `Api` project and by the gateway, and a server that calls
`AddGachnangCoreApi()` / `UseGachnangCoreApi()` gets the whole pipeline: audience routing, authentication state,
localization, per-audience OpenAPI documents, Swagger UI and RFC-problem responses. The rules a contract must follow are
in [CONVENTION.md - Endpoints](../../../CONVENTION.md#endpoints-refit--endpointgenerator); this document describes the
machinery that makes them work.

## The three calls

A server never calls the core API directly for a module - the module's own registration wraps it. `Gachnang.UrlShortener.Api` is the reference:

```csharp
public static IServiceCollection AddGachnangUrlShortenerApi(this IServiceCollection services) => services
    .AddGachnangCoreApi()            // this project
    .AddRefitEndpoints()             // generated: registers the generated endpoint classes
    .Configure<JsonSerializerOptions>(o => o.TypeInfoResolverChain.Add(UrlShortenerJsonSerializerContextPrivate.Default));

public static IApplicationBuilder UseGachnangUrlShortenerApi(this IApplicationBuilder app) => app
    .UseGachnangCoreApi()            // this project: the pipeline
    .UseEndpoints(MapGachnangUrlShortenerApi);

public static void MapGachnangUrlShortenerApi(this IEndpointRouteBuilder routeBuilder)
{
    ShortUrlEndpoints.MapShortUrlRedirect(routeBuilder); // routes the generator cannot express
    routeBuilder.MapRefitEndpoints();                     // generated: everything else
}
```

| Call                | What it does                                                                                              |
| ------------------- | --------------------------------------------------------------------------------------------------------- |
| `AddGachnangCoreApi(this IServiceCollection, ApiAudience[]? apiAudiences = null, string[]? apiVersions = null, IEnumerable<Assembly>? applicationParts = null, Action<OpenApiOptions>? openApiConfiguration = null)` | Registers MVC application parts, OpenAPI documents, the `apiAudience` route constraint, CORS, authentication/authorization, problem details, localization and the two middlewares. |
| `UseGachnangCoreApi(this IApplicationBuilder, Action<SwaggerUiSettings>? swaggerUiConfiguration = null)` | Builds the request pipeline in the required order, maps the OpenAPI documents and `GET /openapi` (the document list), and Swagger UI at `/swagger`. |
| `AddRefitEndpoints()` / `MapRefitEndpoints()` | Generated per module by [Gachnang.Core.Api.EndpointGenerator](../Gachnang.Core.Api.EndpointGenerator/README.md); registers the generated endpoint classes and maps them, returning the convention builders keyed by class. |

`AddGachnangCoreApi` is idempotent for everything that must exist once (it stores a flag with
`TryGetWeakReferenceValue(nameof(AddGachnangCoreApi))`), because each module registration may call it. OpenAPI document
registration runs **before** that guard and is deliberately not guarded this way: it is per audience and version, and
`apiAudiences`/`apiVersions` default to `Public`, `Private` and `ApiConsts.ApiVersion1`. A second call with extra audiences
or versions does not re-register the documents that exist, it only **appends** the missing ones to the singleton
`OpenApiDocumentNameProvider` - so a host can widen the set by calling the module registrations of several modules.

Controllers are added as application parts (and as services) **only** when `applicationParts` is passed; a module that
uses generated endpoints never needs it. It also chains `AddGachnangCoreCommon()` and
`AddGachnangCoreApplicationContract()`, so authentication state, context values and the core JSON resolver chain arrive
with it. CORS is registered as the policy named `default` - `AllowAnyHeader().AllowAnyMethod()` for the origins of
`CorsOption:Origins`; unset means wildcard in Development and a startup failure outside it. The `OpenApiOption`
**configuration keys** are listed under Swagger UI below;
`document.Servers` is cleared on every document so the request origin (and therefore the port Aspire allocates) is used.

## Pipeline order

`UseGachnangCoreApi` chains, in this order and for a reason:

`UseForwardedHeaders` → `UseHttpLogging` → `UseHttpsRedirection` → `UseCors("default")` → `UseRouting` →
`ApiAudienceMiddleware` → `UseAuthentication` → `UseAuthorization` → `AuthenticationStateMiddleware` →
`UseRequestLocalization` → `UseOpenApi` (own `UseEndpoints` with `MapOpenApi().CacheOutput()`) → `UseEndpoints` (map
`GET /openapi`, `ExcludeFromDescription`) → `UseSwaggerUi`.

The two `UseEndpoints` calls are intentional: `MapOpenApi()` serves `/openapi/{documentName}.json`, the second maps the
document-list endpoint the gateway reads. HttpLogging logs request properties, query and response properties/headers with
`CombineLogs = false`.

- `UseForwardedHeaders` runs **first**, before `UseHttpLogging` and before `UseHttpsRedirection`: it is the only component that turns `X-Forwarded-For`, `-Proto` and `-Host` into `RemoteIpAddress`, `Request.Scheme` and `Request.Host`. Everything from `UseAuthentication` on already ran behind it, so the two components the position actually decides are those:
  - `UseHttpLogging` logged the **hop**, not the caller: through the gateway every log line and every audit entry named the gateway address. With the rewrite first the client address is the real one.
  - `UseHttpsRedirection` judged the scheme of the hop. Deployed, TLS ends in front of the stack and the containers listen plain http ([Orchestrations](../../../Orchestrations/README.md)), where the middleware cannot determine an https port and does not redirect at all - in the development model, where a module does have an https port, it decides whether the caller gets its `307`.
  The visible change in development: a caller that uses a plain-http port of a gateway is now redirected to `https://` that same address, because `X-Forwarded-Proto` tells the module the caller came over http. Use the https ports - `https://localhost:8005` and `https://localhost:8000` - rather than `8006`/`8001`, which is the http side of the two gateway profiles.
  The price of running first: forwarded values are only believed from declared proxies - `KnownIPNetworks` and `KnownProxies` are cleared and rebuilt from `ProxyOption:KnownProxies` plus loopback, the local dev gateway's address. Outside Development a host without declared proxies fails to start, see [Configuration](#configuration).
- `ApiAudienceMiddleware` runs **after** routing, because it reads the matched endpoint's metadata.
- `AuthenticationStateMiddleware` runs **after** `UseAuthorization` - it copies `HttpContext.User` into the scoped
  `IAuthenticationState` with `authenticationState.Change(new(user))`, so application code (and the tenant/user query
  filters) never touch `HttpContext`. For an authenticated principal it also sets the `Activity` tags and logging scope
  entries `User.UserId`, `User.TenantId` and, when impersonating, `User.ImpersonatorUserId` and
  `User.ImpersonatorTenantId`.

Both are registered as singletons and invoked through `IMiddleware`, so per-request dependencies have to come from
`HttpContext.RequestServices` - a scoped service injected into their constructor would be captured for the life of the
process.

## Audience and version

The route template of every API carries the audience: `ApiConsts.ApiBaseRoute` is `/api/{apiAudience:apiAudience}` and
the module names its own segment behind it (`/api/{apiAudience:apiAudience}/auth/users/current`). The `{apiAudience}`
token is constrained by `ApiAudienceConstraint`, which accepts only the names of the `ApiAudience` enum
(case-insensitive). `ApiAudienceMiddleware` then compares the requested audience against the `[MapApiAudience(...)]`
metadata on the endpoint and answers plain `404` when the endpoint is not exposed for that audience - an unlisted
audience never leaks as `403`, and an unparsable audience value is a `404` too.

A version is not part of the base route and never added automatically: a route without one is version 1, a module that
versions a group writes the literal (`.../v2/...`). `ApiVersionRegex` reads it back out of the template through
`ApiVersionDescriptionProvider`, which defaults everything else to `ApiConsts.ApiVersion1`, and
`ApiAudienceDescriptionProvider` turns audience and version into the document an operation lands in. A version cannot be
declared optional: ASP.NET only matches an optional parameter at the end of a template, so
`/api/{apiAudience:apiAudience}/auth/{apiVersion:apiVersion?}/users/current` answers the versioned path and `404`s the
versionless one.

## OpenAPI documents

`OpenApiDocumentNameProvider` produces the cross product of audiences and versions and names each document
`{audience}-{version}` lowercased (`public-v1`, `private-v1`, ...). `GET /openapi` (`OpenApiDto.Route`) returns
`[{ apiAudience, apiVersion, documentName, url }]` and is what the gateway aggregates.

Filtering happens through `OpenApiOptionsExtensions`, where each call chains onto the previous `ShouldInclude`:
`ApplyApiAudience(audience)` keeps an operation if it carries no audience metadata (then it is in every document) or the
document's audience; `ApplyApiVersion(version)` does the same with `ApiConsts.ApiVersionPrefix`. Transformers:

| Transformer                      | Applied to             | Effect                                                                |
| -------------------------------- | ---------------------- | --------------------------------------------------------------------- |
| `OAuthSecuritySchemeTransformer` | document                 | Adds the OAuth2 security scheme and per-operation requirements.         |
| `StronglyTypedIdsTransformer`    | schema + operation       | Renders strongly typed ids as their wire format, not as an object.      |
| `XmlCommentTransformer`          | operation + document     | Puts the contract's XML documentation into descriptions and responses.  |
| `RequestLocalizationTransformer` | operation                | Adds the language query parameter for endpoints marked with `[HasLocalization]`. |
| `DocumentInfoTransformer`        | document                 | Writes `OpenApiOption:Document:Title`/`:Description` into the document info; unset or empty keeps the default. |

`XmlComment`/`XmlCommentSchema`/`XmlParameterComment`/`XmlResponseComment` and the singleton `XmlCommentSchemaRegistry`
parse those XML files; `API.props` at the repository root feeds every referenced project's generated XML file to the
compilation as an `AdditionalFile`, which is how the documentation of a *contract in another assembly* reaches the
schema. The same props file disables the `Microsoft.AspNetCore.OpenApi` source generator - it cannot handle overloads
where the document name is not a literal string, and this project generates the documents itself.

Everything configurable is in the `OpenApiOption` section - nothing in the repository's `appsettings*.json` sets it, the
values come from environment variables (`Orchestrations` injects `OpenApiOption__OAuth__*`, see
[Orchestrations/README.md](../../../Orchestrations/README.md)):
`OpenApiOption:OAuth:AuthorizationUrl`, `:TokenUrl`, `:ClientId`, `:ClientSecret`, `:AppName` (default `"Swagger UI"`),
`:UsePkceWithAuthorizationCodeGrant` (default `true`), and `OpenApiOption:Document:Title` / `:Description`, which
`DocumentInfoTransformer` writes into every document's info - unset or empty keeps the `Microsoft.AspNetCore.OpenApi` default.
`swaggerUiConfiguration` is applied **last**, so a host overrides everything above.

`EnableTryItOut` and `WithCredentials` are on, `Path` is `/swagger`, `DocumentPath` is `/openapi/{documentName}.json`, and
`SwaggerRoutesFactory` lists the documents by **uppercased** name (`PUBLIC-V1`, `PRIVATE-V1`). The OAuth2 client requests
the `openid`, `profile` and `roles` scopes. A missing `ClientId` or `ClientSecret` fails startup outside Development
naming the keys - the Swagger UI cannot log in without its OAuth client. In Development the fallback client
`swagger-ui`/`swagger-ui` applies, the one the auth server seeds, so a test host or a bare local run needs no setup.

## Configuration

| Key | Default | Notes |
| --- | --- | --- |
| `CorsOption:Origins` | none | Origins a browser may call from; each entry must be a canonical origin like `https://host:port` (the exact serialization a browser sends: no trailing slash, explicit default port, credentials or fragment) or the `*` wildcard, else startup fails. A `*` entry asks for the wildcard policy explicitly. Unset: wildcard when the host environment (`ASPNETCORE_ENVIRONMENT`) is Development, startup failure otherwise. |  
| `ProxyOption:KnownProxies` | none | Addresses or CIDR networks whose forwarded headers are trusted. Loopback is always trusted. Unset outside Development: startup failure. |
| `OpenApiOption:OAuth:ClientId` / `:ClientSecret` | none | The Swagger UI login client; missing values fail startup outside Development, where the seeded `swagger-ui` client is the fallback. The AppHost injects both. |
| `OpenApiOption:Document:Title` / `:Description` | framework default | Written into every document's info by `DocumentInfoTransformer`. |

Wildcard CORS and implicit proxy trust are Development conveniences; a deployed stack sets real values. The compose
deployment gets them from the two gateway base-url parameters and the `KnownProxyNetwork` parameter,
see [Deployment.md](../../../Orchestrations/Deployment.md).

## Result and problem to HTTP

The bridge from `Result<TValue, TProblem>` to `IResult` lives here, not in the contract:

| Method                                                       | Result                                                            |
| ------------------------------------------------------------ | ----------------------------------------------------------------- |
| `result.ToOkResult(options)`                                   | `200` with the value, or the problem.                                |
| `result.ToCreatedResult(options)`                              | `201` with the value, or the problem.                                |
| `result.ToResult(options, statusCode)`                         | The shared implementation: `Match` → `TypedResults.Json(...)` / `ToResultProblem()`. |
| `problem.ToResultProblem()`                                    | `TypedResults.Problem(problem.ToProblemDetails())`.                  |
| `problem.ToProblemDetails()`                                   | Core `Problem` → MVC `ProblemDetails`; `ValidationProblem` becomes `ValidationProblemDetails` with its `Errors`; `ForbiddenProblem` adds the `missingRight` extension key (`nameof(ForbiddenProblem.MissingRight)` lowercased on its first letter). |

Because the mapping is a single `Match`, an endpoint method contains no branching:
`return (await _service.CreateAsync(dto, httpContext.RequestAborted)).ToCreatedResult(_jsonSerializerOptions);`

All four take `this in Result<TValue, TProblem>` (the result is not copied) and `ToResultProblem` is generic on
`TProblem : Problem`, so a module's own problem type works too.

`StatusCodes` mirrors the ASP.NET constants for the contract attributes.

`AddProblemDetails` is wired with `CustomizeProblemDetails`, which does two things beyond the framework default. A thrown
`ProblemException` is converted with `ToProblemDetails()` and the status code is taken from it (falling back to `500`);
any `ProblemException` whose problem is **not** a `ConcurrencyProblem` also logs a warning - "A ProblemException was thrown
which indicates a wrongfully used result-pattern" - because problems are meant to be returned, not thrown. Every problem
response then carries `traceId`, `spanId`, `parentId` (from `IActivityState`) and `isAuthenticated`, plus `userId`,
`userName`, `tenantId`, `tenantName` when authenticated.

## Parameter binding

The generator turns a Refit contract into a minimal api delegate, so the binding rules of a minimal api apply to every
contract - including the ones that fail while the endpoint is built rather than at the call. A list that travels in the
query string MUST be an array. Measured on `Microsoft.AspNetCore.App` 10.0 in a host with the same shape as the generated
code (`MapMethods(path, verbs, (Delegate)handler)`, request `?names=a&names=b`):

| Parameter                                   | Result of the request |
| ------------------------------------------- | --------------------- |
| `string[] names`, `[FromQuery] string[] names` | binds, both values arrive; no key at all gives an empty array, not a `400` |
| `[FromQuery] StringValues names`            | binds, but it is a framework type no client and no contract should carry |
| `[FromQuery]` on `List<string>`, `IList<string>`, `IReadOnlyList<string>`, `IReadOnlyCollection<string>`, `IEnumerable<string>` | the endpoint throws while it is built: `names must have a valid TryParse method to support converting from a string.` |
| `IEnumerable<string> names` without an attribute | builds and answers, the parameter arrives **empty**, no error anywhere |

The read-only interfaces are the better types everywhere else in a contract, and none of them binds here: the array stays
in the signature and the implementation treats it as read-only. The last row is the dangerous one, it is wrong in silence.
A single value per key is the only form an interface can express; several values per key are sent as repeated keys
(`?names=a&names=b`), which is what Refit does with an array parameter.

## ETags

`ETagHelper.BuildEtag(concurrencyToken, languageDependent = true, suffix = null)` builds the tag from
`{assemblyWriteTime}_{concurrencyToken}[_{culture}][_{suffix}]`, joined with `_`, using the current UI culture when
`languageDependent`. The assembly write time is part of the tag on purpose: a new deployment changes every tag, so a client
never replays a tag generated by an older build. A missing concurrency token falls back to `0`.

The `HandleEtagAsync` overloads only handle `If-None-Match`: an equal tag answers `304` with `Cache-Control: no-cache`
before the service is called; anything else runs the result factory and writes the new `ETag` header when the result is a
success (`2xx`/`3xx`) or carries no status code. There is **no** `If-Match` support - optimistic concurrency is enforced by
`ConcurrencyToken` in the DTO and `ConcurrencyProblem` on update, not by a precondition check here. For endpoints whose
representation is a projection rather than a single entity, the `suffix` carries the discriminating part, e.g.
`"{Take}:{Skip}:{SortOrder}:{FullText}:..."` for a paged list.

### When to use it

Wrap a `GET` in `HandleEtagAsync` wherever the module exposes a `GetMaxConcurrencyToken<X>Async` for the aggregate the read
answers from. That token is the validator: it is the maximum concurrency token over the whole table, so a write anywhere in
the aggregate changes every tag of the family. It invalidates too much and never too little, which is the only direction a
cache may fail in, and the client that replays `If-None-Match` gets its `304` without the service being called at all.

| Read                                                                                       | Token                                     |
| ------------------------------------------------------------------------------------------ | ----------------------------------------- |
| users, user by id, user with roles, user tenants, two-factor providers, user existence       | `GetMaxConcurrencyTokenUsersAsync`          |
| the right definitions: `/rights/**`, right by id and by name, right history                  | `GetMaxConcurrencyTokenRightsAsync`         |
| what a role ends up with: `/rights/by-role-name`, `/rights/by-role-names`                    | `GetMaxConcurrencyTokenRoleRightMappingAsync` |
| what a role was given: `/role-rights/**`, `/rights/by-role-id`                               | `GetMaxConcurrencyTokenRoleRightsAsync`     |
| the role definitions and their translations: `/roles/**`                                     | `GetMaxConcurrencyTokenRolesAsync`          |
| role inheritance: `/role-role-rights/**`                                                     | `GetMaxConcurrencyTokenRoleRoleRightsAsync` |

The reads that stay untagged do it on purpose, and the reason is always that no single token validates them: every
`Tenants` read, because the module exposes no concurrency token for tenants, so the tag would be a constant that only the
deployment time changes; `roles/{authRoleId}/claims`
answers from `AuthRoleClaims` and writing a claim does not move the roles token; `role-rights/{roleId}/composition` spans
the assignments and the inheritance, so it would need both tokens combined - a combined tag is a call to both before the
result is known, which costs the request the caching was meant to save, so it stays untagged until a read needs it badly
enough to pay.

## Used by

`Gachnang.Gateway.Server` and the `Api` project of every module (which passes the generated endpoint classes through the
generator `Gachnang.Core.Api.EndpointGenerator`). Contracts normally need only the smaller
[Gachnang.Core.Api.Shared](../Gachnang.Core.Api.Shared/README.md) - `ApiAudience`, `ApiConsts` and the metadata attributes
all live there, and they are what a contract such as `IAuthRightServicePrivate` actually uses.

Known deviation: `Gachnang.Auth.Application.Contract.Private` references this whole project although its code only needs
`Api.Shared`, which pulls ASP.NET into a contract project against the layer rule in
[CONVENTION.md - Layer structures](../../../CONVENTION.md#layer-structures). Narrowing that reference to `Api.Shared` would
remove it; until then treat it as the one exception, not a pattern to copy.

## TODOs

- [ ] Add a test project. Nothing here is covered: the audience gate (`ApiAudienceMiddleware`, `ApiAudienceConstraint`), the problem mapping (`ProblemExtensions.ToProblemDetails`, `CustomizeProblemDetails`), the OpenAPI document cross-product and `GET /openapi`, `ETagHelper`, and the pipeline order `UseGachnangCoreApi` builds.
  - Why: this project decides who may reach an endpoint and what a rejected caller sees. An audience rule that stops answering 404 answers with somebody else's data, and the pipeline order is the kind of defect that only shows up in production, so it needs tests rather than a review.
- [ ] Support conditional writes. `Caches/ETagHelper.cs` implements `If-None-Match` and 304 only - there is no `If-Match` and no 412.
  - Why: the core publishes an ETag a client cannot use to write safely, so optimistic concurrency still rides on the token inside the DTO; two mechanisms are documented and only one of them is standard HTTP, which means a client written against the spec gets no protection against lost updates.
- [ ] Allow credentialed cross-origin calls. With the wildcard policy no credentials ride along, and with configured origins `WithCredentials` is still not set on the policy; the Swagger UIs log in through the gateway same-origin, so nothing needs it today.
  - Why: a future browser client on its own origin calling a module api with cookies needs `AllowCredentials` beside its origins; until then the option is speculation.
