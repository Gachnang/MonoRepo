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
with it. CORS is registered as the policy named `default` with `AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()` -
wildcard, not host-configurable. The `OpenApi` and `OpenApiOption` **configuration keys** are listed under Swagger UI below;
`document.Servers` is cleared on every document so the request origin (and therefore the port Aspire allocates) is used.

## Pipeline order

`UseGachnangCoreApi` chains, in this order and for a reason:

`UseHttpLogging` → `UseHttpsRedirection` → `UseCors("default")` → `UseRouting` → `ApiAudienceMiddleware` →
`UseForwardedHeaders` → `UseAuthentication` → `UseAuthorization` → `AuthenticationStateMiddleware` →
`UseRequestLocalization` → `UseOpenApi` (own `UseEndpoints` with `MapOpenApi().CacheOutput()`) → `UseEndpoints` (map
`GET /openapi`, `ExcludeFromDescription`) → `UseSwaggerUi`.

The two `UseEndpoints` calls are intentional: `MapOpenApi()` serves `/openapi/{documentName}.json`, the second maps the
document-list endpoint the gateway reads. HttpLogging logs request properties, query and response properties/headers with
`CombineLogs = false`.

- `UseForwardedHeaders` runs **after** `UseHttpsRedirection` and `UseRouting` on purpose: applied earlier, every plain-http call through a gateway is answered by the redirect middleware with a `307` to the upstream's own https port (`GET http://localhost:8006/api/public/v1/users/current` → `https://localhost:8010/...`), an address the caller cannot reach. The forwarded values still apply to authentication, authorization and the endpoints.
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

The route template of every API carries the audience: `ApiConsts.ApiBaseRouteV1` is
`/api/{apiAudience:apiAudience}/v1`. The `{apiAudience}` token is constrained by `ApiAudienceConstraint`, which accepts
only the names of the `ApiAudience` enum (case-insensitive). `ApiAudienceMiddleware` then compares the requested
audience against the `[MapApiAudience(...)]` metadata on the endpoint and answers plain `404` when the endpoint is not
exposed for that audience - an unlisted audience never leaks as `403`, and an unparsable audience value is a `404` too.

Versions are plain route segments (`v1`, `v2` in `ApiConsts`) plus `ApiVersionRegex` for extracting the version from a
template; `ApiVersionDescriptionProvider` and `ApiAudienceDescriptionProvider` feed both into the API explorer.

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

`XmlComment`/`XmlCommentSchema`/`XmlParameterComment`/`XmlResponseComment` and the singleton `XmlCommentSchemaRegistry`
parse those XML files; `API.props` at the repository root feeds every referenced project's generated XML file to the
compilation as an `AdditionalFile`, which is how the documentation of a *contract in another assembly* reaches the
schema. The same props file disables the `Microsoft.AspNetCore.OpenApi` source generator - it cannot handle overloads
where the document name is not a literal string, and this project generates the documents itself.

Everything configurable is in the `OpenApiOption` section - nothing in the repository's `appsettings*.json` sets it, the
values come from environment variables (`Orchestrations` injects `OpenApiOption__OAuth__*`, see
[Orchestrations/README.md](../../../Orchestrations/README.md)):
`OpenApiOption:OAuth:AuthorizationUrl`, `:TokenUrl`, `:ClientId`, `:ClientSecret`, `:AppName` (default `"Swagger UI"`),
`:UsePkceWithAuthorizationCodeGrant` (default `true`), and `OpenApiOption:Document:Title` / `:Description` (both default
`"API Documentation"`) - nothing reads the `Document` options today, no transformer writes them into a document, so the
title and description stay at the `Microsoft.AspNetCore.OpenApi` defaults. `swaggerUiConfiguration` is applied **last**,
so a host overrides everything above.

`EnableTryItOut` and `WithCredentials` are on, `Path` is `/swagger`, `DocumentPath` is `/openapi/{documentName}.json`, and
`SwaggerRoutesFactory` lists the documents by **uppercased** name (`PUBLIC-V1`, `PRIVATE-V1`). The OAuth2 client requests
the `openid`, `profile` and `roles` scopes. When `ClientId` or `ClientSecret` is empty it falls back to
`swagger-ui`/`swagger-ui` so local development works (the fail-fast `throw` is commented out in
`ServiceRegistrationCoreApi`) - a host that must not offer a fallback checks its own configuration, as the gateway does.

`AddOpenApi` additionally reads an `OpenApi` section into a local `OpenApiOption` (`ServiceRegistrationCoreApi.cs:160`).
Nothing uses that local: the transformer and Swagger UI both resolve `IOptions<OpenApiOption>`, bound from
`OpenApiOption`. Configuring only `OpenApi:*` therefore silently does nothing - always use `OpenApiOption:*`.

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

## Used by

`Gachnang.Gateway.Server` and the `Api` project of every module (which passes the generated endpoint classes through the
generator `Gachnang.Core.Api.EndpointGenerator`). Contracts normally need only the smaller
[Gachnang.Core.Api.Shared](../Gachnang.Core.Api.Shared/README.md) - `ApiAudience`, `ApiConsts` and the metadata attributes
all live there, and they are what `IAuthRightServiceApi` actually uses.

Known deviation: `Gachnang.Auth.Application.Contract.Private` references this whole project although its code only needs
`Api.Shared`, which pulls ASP.NET into a contract project against the layer rule in
[CONVENTION.md - Layer structures](../../../CONVENTION.md#layer-structures). Narrowing that reference to `Api.Shared` would
remove it; until then treat it as the one exception, not a pattern to copy.

## TODOs

- [ ] Add a test project. Nothing here is covered: the audience gate (`ApiAudienceMiddleware`, `ApiAudienceConstraint`), the problem mapping (`ProblemExtensions.ToProblemDetails`, `CustomizeProblemDetails`), the OpenAPI document cross-product and `GET /openapi`, `ETagHelper`, and the pipeline order `UseGachnangCoreApi` builds.
  - Why: this project decides who may reach an endpoint and what a rejected caller sees. An audience rule that stops answering 404 answers with somebody else's data, and the pipeline order is the kind of defect that only shows up in production, so it needs tests rather than a review.
- [ ] Support conditional writes. `Caches/ETagHelper.cs` implements `If-None-Match` and 304 only - there is no `If-Match` and no 412.
  - Why: the core publishes an ETag a client cannot use to write safely, so optimistic concurrency still rides on the token inside the DTO; two mechanisms are documented and only one of them is standard HTTP, which means a client written against the spec gets no protection against lost updates.
- [ ] Make CORS configurable. `ServiceRegistrationCoreApi.cs:99` registers the policy `default` as allow any header, any method, any origin.
  - Why: that is acceptable for a local development gateway and wrong for anything deployed, and it permanently rules out credentialed cross-origin calls; the origins have to come from configuration with the wildcard limited to Development.
- [ ] Restrict the forwarded headers. `ServiceRegistrationCoreApi.cs:120-121` clear `KnownIPNetworks` and `KnownProxies`, so every client is trusted as a proxy.
  - Why: behind the gateway that lets a caller forge its own address in the logs and audit trail, and a forged `X-Forwarded-Proto` switches the https redirect and HSTS behaviour off; the proxies have to be declared per host for the values to mean anything.
- [ ] Apply the OpenAPI options. `OpenApiOption` binds a document title and description that no code reads, and `ServiceRegistrationCoreApi.cs:160` reads an `OpenApi` configuration section into a local that is never used.
  - Why: a host can set both keys, observe nothing and no warning, and then hunt for the cause in the wrong project; a bound option that does nothing is worse than no option because it claims to work.
- [ ] Stop guessing the Swagger client. The OAuth client id and secret fall back to `swagger-ui` where the fail-fast check is commented out.
  - Why: a missing or wrong client id then surfaces as an unexplained redirect inside the Swagger UI instead of a startup message naming the key, and every developer pays for the guess in debugging time.
