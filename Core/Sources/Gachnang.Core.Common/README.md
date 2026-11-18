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

Authorisation (`HasRightAsync`, `GetRightsAsync`, `ValidateRightAsync`) is resolved from `IAuthorisation` lazily through
the service provider, which keeps this project independent of any concrete rights store - the module supplies it.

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
