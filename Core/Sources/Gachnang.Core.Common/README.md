# Gachnang.Core.Common

_The implementations behind the contracts in `Gachnang.Core.Domain.Shared`, plus the primitives everyone injects._

`Gachnang.Core.Domain.Shared` says what authentication state, caching or id generation is; this project says how it
behaves. It references only `Gachnang.Core.Domain.Shared` and the `Microsoft.Extensions.*` abstraction packages, so it
stays free of EF Core, ASP.NET and Redis - those details are pushed further up the graph.

## How to use

Register it once, at the composition root, before the registrations of any project that builds on it:

```csharp
services.AddGachnangCoreCommon();
```

The call is idempotent: it stores a weak-reference guard (`ObjectExtensions.SetWeakReferenceValue`) and returns
immediately when it has already run, so the many `AddGachnangCore*` methods can all call their dependencies safely.

What it registers:

| Service                                             | Lifetime  | Implementation                   |
| --------------------------------------------------- | --------- | -------------------------------- |
| `TimeProvider`                                       | Singleton | `TimeProvider.System`            |
| `IGuidGenerator`                                     | Singleton | `GuidGenerator`                  |
| `ILookupNormalizer`                                  | Singleton | `UpperInvariantLookupNormalizer` |
| `IActivityState`                                     | Singleton | `ActivityState`                  |
| `IStringLocalizer`, `IStringLocalizerFactory`, `IStringLocalizer<T>` | Singleton | `NullStringLocalizer*` |
| `IContextValue<AuthenticationStateValue?>`           | Singleton | `ContextValue<TValue>`           |
| `IAuthenticationState`                               | Scoped    | `AuthenticationState`            |

Inject `TimeProvider` instead of using `DateTimeOffset.UtcNow`, and `IGuidGenerator` instead of `Guid.NewGuid()`:
`GuidGenerator` creates **version 7** GUIDs (`Guid.CreateVersion7(_timeProvider.GetLocalNow())`), which are time-ordered
and therefore keep clustered indexes in SQL Server sequential. Both are seams for tests - replace the provider and time
becomes controllable.

## Caching: `ICache` and `ICacheTransaction`

`ICache` is the cache contract used from application code: `GetOrCreateAsync` (with and without a `state` argument, so
no closure allocation is needed on the hot path), `SetAsync`, `RemoveAsync`, `RemoveByTagAsync` and
`TryGetValueAsync` returning `CacheTryGetResult<T>` (implicitly convertible to `bool` and to `T?`, and deconstructable).
Tag-based removal is the reason `SetAsync` takes `tags`: invalidate a whole group without knowing every key.

The read methods never alter cache state. The write methods are buffered **while a cache transaction is open** and
applied immediately otherwise. `ICacheTransaction` adds `IsOpen`, `Begin()`, `Rollback()` and `SaveChangesAsync()`:

- Buffered writes are visible to reads right away (read-your-writes), so code inside a unit of work sees its own changes.
- `SaveChangesAsync` closes the transaction first and only then flushes, in issue order; a write issued during the
  flush is applied directly instead of being buffered again.
- `Rollback` throws the buffered writes away.
- It is intended to be driven by the unit of work, not by feature code - see
  [CONVENTION.md - Unit of Work](../../../CONVENTION.md#unit-of-work).

The implementations are **not** in this project: `Gachnang.Core.Application` registers `TransactionalCache` (the
buffering decorator) over `HybridCacheProxy` (over `Microsoft.Extensions.Caching.Hybrid.HybridCache`), and resolves
`ICache` and `ICacheTransaction` to that same scoped instance. One instance per scope means every unit of work in the
scope shares one buffer - which is the point.

## Authentication state

`AuthenticationState` is the `IAuthenticationState` implementation: a thin, scoped facade over the
`IContextValue<AuthenticationStateValue?>` registered above. Every property (`UserId`, `TenantId`, `Roles`,
`ImpersonatorUserName`, ...) reads a claim through `ClaimsPrincipalExtensions`, so there is exactly one place where the
claim names in `GachnangClaimTypes` are interpreted. `IsAuthenticated` is annotated
`[MemberNotNullWhen(true, nameof(UserId), nameof(UserName))]`, so the compiler enforces the check before the id is used.

The rights checks (`HasRightAsync`, `GetRightsAsync`, `ValidateRightAsync`) are part of `IAuthenticationState`.
`AuthenticationState` lazily resolves `ICurrentUserRightsProvider`, `ICache` and `TimeProvider`; it caches successful
rights per user, tenant and impersonator identity until the JWT expiration (or the cache default TTL when `exp` is
absent), tagged with `GachnangCacheTags.AuthRights` so Auth invalidations clear the entries. Faults are not cached and
unauthenticated callers receive `UnauthorizedProblem`.

`Change(newValue)` gives the "run the rest of this block as another user" primitive used by background jobs and
delegated access; the returned `IDisposable` restores the previous value.

## Localizations are a no-op by default

`NullStringLocalizer` returns the requested key as the text and marks it resource-not-found. Nothing in the core
localises; a host that wants real translations registers its own `IStringLocalizerFactory` and it wins over the null
implementation by being registered later... which it must be - see `TryGet` below.

## Service collection helpers

| Method                                             | Why it exists                                                                                                     |
| -------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| `TryGet<TService>(out ServiceDescriptor?)`         | Look at the registrations *before* the container is built. Last registration wins, which matches DI resolution, so a host can genuinely override a core default. |
| `TryGet<TService>(serviceKey, ...)`                | Same for keyed services.                                                                                           |
| `AddContextValue<TValue>(initialState)`            | Register an ambient value (see `Gachnang.Core.Domain.Shared`).                                                     |
| `AddContextSwitch<TSwitch>(initialState)`          | Register an ambient on/off switch, e.g. the query-filter switches.                                                 |
| `AddForward<TService, TServiceToForwardTo>()`      | Expose an existing registration under a second interface instead of registering a second implementation.           |
| `GetConfiguration()`                               | Read `IConfiguration` from the `IServiceCollection` during registration (through `HostBuilderContext`), where no provider has been built yet. |

## Used by

`Gachnang.Core.Api`, `Gachnang.Core.Application`, `Gachnang.Core.Domain` and, through them, every module and server.

## TODOs

- [ ] Deliver localisation or withdraw it. `NullStringLocalizer` is the only `IStringLocalizer` implementation and the repository contains no resource file at all, while `Gachnang.Core.Api` adds and uses request localisation and `[HasLocalization]` advertises a language parameter to clients.
  - Why: a caller that sends another language today gets the default text with no signal that the request was ignored, and `IMultiLingualObject` has translations to store but nowhere to serve them from; either ship resources for the text that reaches a client - validation messages and problem titles first - or stop advertising the parameter.
- [ ] Test `Identity/AuthenticationState.cs`. Claim reading, `Change`, the `IsAuthenticated` pairing and the delegated-access path have no tests.
  - Why: every service of every module opens with a right check against this type, so it is the identity gate of the platform; a wrong claim name does not fail, it reads as anonymous, which is the worst possible failure mode for an authorisation primitive.
- [ ] Test the primitives. `Common/GuidGenerator.cs` (version 7 ordering), `Common/UpperInvariantLookupNormalizer.cs`, `Common/ActivityState.cs` and the `Caching/CacheTryGetResult.cs` conversions are uncovered.
  - Why: the v7 ordering is what keeps clustered indexes cheap and the normalizer is what makes a unique name lookup case-insensitive; both are behaviour a caller relies on that no signature and no compiler can express.
- [ ] Test the registration guard of `AddGachnangCoreCommon`. The check against registering twice is itself untested.
  - Why: hosts reach this method both directly and through `AddGachnangCoreApi`, so the second call happens in practice, and the outcome of a broken guard is a container that resolves a different implementation than the one a module registered.
