# Gachnang.Core.Application

_The application-layer infrastructure every module service runs on: a cache that obeys the unit of work._

A module's `Application` project contains the services and managers; this project contains what they all need but no
single domain owns. It references `Gachnang.Core.Application.Contract` and `Gachnang.Core.Common` - **not** the
persistence layer - and its one real job is to make caching transactional, plus a paging mapper.

## How to use

```csharp
services.AddGachnangCoreApplication();
```

Idempotent (guarded with `TryGetWeakReferenceValue(nameof(AddGachnangCoreApplication))`), so every module registration
may chain it. It also chains `AddGachnangCoreCommon()`. It configures `AddHybridCache` and then registers:

| Registration                                                                                   | Lifetime | Notes                                                            |
| ---------------------------------------------------------------------------------------------- | -------- | ---------------------------------------------------------------- |
| `HybridCacheProxy`                                                                               | Scoped   | Thin adapter over `Microsoft.Extensions.Caching.Hybrid.HybridCache`. |
| `TransactionalCache`                                                                             | Scoped   | Decorator around `HybridCacheProxy`, holds the pending changes.    |
| `ICache` -> `TransactionalCache`, `ICacheTransaction` -> `TransactionalCache`                     | Scoped   | **Same instance** behind both interfaces - that is what lets the unit of work flush it. |
| Keyed `JsonSerializerOptions` for `IHybridCacheSerializer<>` (`AddKeyedTransient`)                | Transient | Resolves to the application's `JsonSerializerOptions` (`GetRequiredService`), so cached values use the registered contexts and id converters. |

HybridCache defaults set here: `MaximumPayloadBytes = 1 MiB`, `MaximumKeyLength = 1024`, default entry `Expiration =
300s` and `LocalCacheExpiration = 120s`.

## Why the cache needs a transaction

`ICache` (in `Gachnang.Core.Common/Caching`) is the write-through surface application code uses. `ICacheTransaction`
extends it with `Begin()`, `Rollback()`, `SaveChangesAsync()` and `IsOpen`. Without a transaction, a cache write next to
a database write would publish state that the unit of work might still roll back - or a concurrent reader would
repopulate the entry from uncommitted data.

`TransactionalCache` therefore:

- **Buffers writes** (`SetAsync`, both `RemoveAsync` overloads, both `RemoveByTagAsync` overloads) as `PendingChange`
  records instead of applying them. `RemoveAsync(keys)` becomes one change per key. Buffering and the open-state check
  share one critical section (`TryBuffer`), so a write is either buffered or applied for real - never dropped in between.
  With **no open transaction** every method is a plain pass-through to `HybridCacheProxy`.
- **Shadows reads** (`ExistsAsync`, `TryGetValueAsync`, `GetOrCreateAsync`): if the key is covered by a pending change -
  directly, or by a pending tag removal - the buffered result is returned and the inner cache is not touched. Code
  inside a unit of work sees its own writes.
- **Applies on flush**: `SaveChangesAsync` takes the buffer under a write lock, clears it and closes the transaction,
  then applies each change *individually*. One failing change does not drop the ones behind it; the failures are put back
  into the buffer and re-thrown together as an `AggregateException`. The pending lock (`ReaderWriterLockSlim`) is never
  held across an `await` - it is thread-affine, so a continuation could neither release it nor reach the buffer.
- **Discards on rollback**: `Rollback()` clears the buffer and closes; nothing reaches the inner cache. `Dispose()` calls
  `Rollback()` - a scope that ends without committing loses its pending cache writes, which is the point - and deliberately
  does **not** dispose the `ReaderWriterLockSlim`, so an in-flight flow on the same scoped instance keeps working as a
  pass-through.

The errors are explicit: opening twice throws `"The cache transaction has already begun and is already open. Save or
discard the pending changes before beginning a new one."`.

The other half of the story is in
[Gachnang.Core.Persistence - Unit of work](../Gachnang.Core.Persistence/README.md#unit-of-work-what-happens-behind-the-scenes):
`UnitOfWork.CommitAsync` flushes this cache **after** the database commit and treats a failed flush as a logged error,
because the database can no longer be undone. Failed changes then wait in the buffer for the next flush, and until then
the affected entries stay stale for at most their expiration - 300 seconds with the defaults above.

## Paging

`PagedResultExtensions.Map<TMapped, TData>(source, mapFunc)` maps `PagedResult<TData>.Data` to another type and carries
`TotalCount` across. It is how a service turns a repository page of entities into a page of DTOs without losing the
count needed for paging metadata.

## Cache probe helper

`HybridCacheExtensions` (internal) supplies what HybridCache does not have: `ExistsAsync` and `TryGetValueAsync<T>`.
Both are implemented with `GetOrCreateAsync` and a factory that flips an `exists` flag, using
`HybridCacheEntryFlags.DisableLocalCacheWrite | DisableDistributedCacheWrite` so the probe can never write the fallback
value into a cache tier.

## Used by

Every module's `Application` project (`Gachnang.Auth.Application`, `Gachnang.UrlShortener.Application`), which resolves
`ICache` in services and `ICacheTransaction` in the unit of work, and `Gachnang.Core.Shedulers` for background work that
touches cached state.

`AssemblyInfo.cs` grants `InternalsVisibleTo` to `Gachnang.Core.Application.Tests`, `Gachnang.Auth.Application.Tests`
and `DynamicProxyGenAssembly2` - so module tests can reach internals here; new internals should stay internal rather than
widening the list further.

## TODOs

- [ ] Test the paging mapper. `PagedResultExtensions.Map` has no test.
  - Why: it sits between an entity page and a DTO page in every list service of every module, and a page count or skip value that is quietly wrong is only visible to a client showing the user the wrong number of pages.
- [ ] Test the cache stack beyond the transactional buffer. `Caching/HybridCacheProxy.cs` and the idempotency of `AddGachnangCoreApplication` are uncovered.
  - Why: the proxy is where the two documented expirations, the tag handling and the try-get conversions meet, and a host can call the registration twice without anything pinning what the second call leaves behind.
- [ ] Expose the rest of the HybridCache entry options. `CacheEntryOptions` carries only the absolute expiration; there is no local (in-process) expiration and no per-entry priority.
  - Why: the documented pair of expirations is a global default, so a hot lookup that wants a short local cache and a setting that wants none get the same behaviour, and the caller cannot influence it without bypassing `ICache`.
- [ ] Define a cache key convention. Keys and tags are free-form strings with no builder and no validation before they reach HybridCache.
  - Why: HybridCache rejects invalid keys at the call site, so a module learns its key format in production, and nothing prevents two features from choosing the same key for two different objects - which reads as corrupt data.
- [ ] Make a failed cache flush visible. A flush that throws during commit is logged and swallowed while the entries stay buffered.
  - Why: the documented consequence is a stale entry for as long as the expiration, but there is no counter, so an operator cannot tell one unlucky restart from a cache that has failed to invalidate for a week.
