# Gachnang.Core.ApiClient

_Callers get the same `Result<T, Problem>` they return: the Refit plumbing that makes a remote call look local._

The client counterpart of [Gachnang.Core.Api](../Gachnang.Core.Api/README.md). A module's `ApiClient.Public` /
`ApiClient.Private` project references this and registers the generated Refit client for its own contract interfaces, so
calling code injects `IShortUrlServicePublic` and cannot tell whether it talks to an in-process service or to the
gateway. It references `Gachnang.Core.Api.Shared` and `Gachnang.Core.Application.Contract` only - no ASP.NET.

## How to use

```csharp
public static IServiceCollection AddGachnangUrlShortenerApiClientPublic(this IServiceCollection services) => services
    .AddGachnangCoreApiClient(ApiAudience.Public)
    .ConfigureJsonSerializerOptions(
        [UrlShortenerJsonSerializerContextPublic.Default],
        [new ShortUrlId.ShortUrlIdSystemTextJsonConverter()])
    .AddGachnangCoreRefitClient<IShortUrlServicePublic>(new Uri("https://localhost:8000"))
    .Services;
```

| Member                                                            | What it does                                                                                       |
| ----------------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| `AddGachnangCoreApiClient(apiAudience)`                             | Chains `AddGachnangCoreApplicationContract()`, adds `ResultJsonConverterFactory`, and registers a singleton `RefitSettings` for that audience. |

| `AddGachnangCoreRefitClient<TInterface>(settingsFactory?)`          | `AddRefitGeneratedClient<TInterface>` (Refit 16 source generation), optionally with per-client `RefitSettings` tweaks. |
| `AddGachnangCoreRefitClient<TInterface>(baseAddress, settingsFactory?)` | The same plus `ConfigureHttpClient(c => c.BaseAddress = baseAddress)`.                          |
| `HttpClientBuilderExtensions.AddApiAudienceHandler(builder, audience)` | Adds `ApiAudienceHandler` to a builder you configure yourself.                                 |
| `HttpClientExtensions.ToResultAsync<TValue, TProblem>(response, options?, ct)` | Turns an `HttpResponseMessage` into a `Result`: success body as `TValue`, error body as `TProblem`. |

Constraint worth knowing before a second module client is added: the audience is baked into a **singleton** `RefitSettings`
(`HttpMessageHandlerFactory = () => new ApiAudienceHandler(apiAudience)`), so it is shared by every Refit client in the
process. Registering both `ApiClient.Public` and `ApiClient.Private` in one host adds two `RefitSettings` descriptors and
the clients get whichever the container resolves - not one client per audience. No host does this today (only
`AddGachnangAuthApiClientPublic` is registered, by `Gachnang.UrlShortener.Application`); if a host ever needs both
audiences, the per-builder `AddApiAudienceHandler` is the way to give one client its own audience instead.

## The audience is a client-side rewrite

`ApiAudienceHandler` is a `DelegatingHandler` that replaces the literal `{apiAudience:apiAudience}` token in the request
URI with the audience it was constructed with. One generated contract therefore serves both gateway instances: point the
client at the public gateway, register it with `ApiAudience.Public`, and every route becomes `/api/public/auth/...`.

`RefitSettings.AllowUnmatchedRouteParameters = true` is what keeps Refit from failing on that token - no method
parameter supplies it. This is also the reason `RF015` is suppressed repo-wide (see
[Gachnang.Core.Api.Shared](../Gachnang.Core.Api.Shared/README.md)).

## Errors are values, not exceptions

The configured `ExceptionFactory` returns `null` - no exception - when the status is below `400`, or when the response
body is JSON. So a `400` validation problem, a `404` or a `403` with its `missingRight` extension comes back as a normal
deserialized body, and `ResultJsonConverterFactory` decides which side of `Result<TValue, TProblem>` it belongs to by
inspecting the JSON shape (`IsProblemShape`) rather than the status code. Only transport failures and non-JSON errors
surface as `ApiException`.

`ContentSerializer` is `SystemTextJsonContentSerializer` over the *registered* `JsonSerializerOptions`, which is why the
module registration above adds its own `JsonSerializerContext` and id converter **before** `AddGachnangCoreRefitClient`:
the settings resolve the options lazily, but the options instance itself is shared and must be complete by the first
call.

Practical consequences for calling code:

- Check `IsSuccess`; do not wrap the call in `try`/`catch` for expected failures - the problem is the return value, as
  in [CONVENTION.md - Result-Pattern](../../../CONVENTION.md#result-pattern-with-problem).
- A non-JSON error (gateway `502` HTML page, proxy timeout) still throws `ApiException`; that is a real infrastructure
  failure and should stay exceptional.
- The problem types must be registered in the JSON resolver chain. `AddGachnangCoreApplicationContract()` - which
  `AddGachnangCoreApiClient` chains - adds the core problem types through the internal `CoreJsonSerializerContext`; a custom
  `TProblem` needs the module's own context passed to `ConfigureJsonSerializerOptions`, otherwise the error body
  deserializes into an empty problem.

## Used by

The `ApiClient.Public` / `ApiClient.Private` project of each module - which is the only sanctioned way to call another
module or a remote system, as used by `Gachnang.UrlShortener.Application` on `Auth.ApiClient.Public`.

## TODOs

- [ ] Add a test project. `ApiAudienceHandler`, the result JSON converter factory and `ToResultAsync` have no tests.
  - Why: these three are the reason a module call still returns a result instead of throwing; a regression here turns a handled 404 in one module into an unhandled 500 in another, and the stack trace points at the caller, not at this project.
- [ ] Provide a way to resolve the address of another module. Nothing here reads configuration or service discovery, so every module client hard-codes a loopback address with a `Define how to save and retrieve the BaseAddress of modules` comment left in its registration.
  - Why: the transport is owned by this project, so the address resolution belongs here too - a configuration key per audience, or Aspire service discovery; until then no module can be deployed anywhere except behind a gateway on that fixed address.
- [ ] Carry the caller's identity across the hop. No handler attaches an access token to an outgoing request.
  - Why: a call from one module to another therefore arrives anonymous, so the receiving module cannot tell who asked and the audience constraint is the only authorisation a remote call gets; a client-credentials or on-behalf-of flow has to exist before a module can enforce its own rights on a call it received.