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
