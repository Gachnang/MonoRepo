# Gachnang.Core.Domain

_The domain-side contracts: how data is accessed, and what the persistence engine owes every entity._

This project sits between `Gachnang.Core.Domain.Shared` (marker interfaces, results, ids) and
`Gachnang.Core.Persistence` (EF Core). It declares repository contracts, the unit-of-work contract and the
filter/trigger vocabulary - **without referencing EF Core at all**, so a module's `Domain` project stays free of any
database dependency while still being able to say "this aggregate is soft deleted" or "give me a paged list".

## How to use

`AddGachnangCoreDomain()` is chained by the higher-level registrations (`Gachnang.Core.Persistence` and the module
registrations do it), so application code rarely calls it directly. Like the other core registrations it is idempotent
(`TryGetWeakReferenceValue(nameof(AddGachnangCoreDomain))`) and chains `AddGachnangCoreCommon()`. It registers every
filter and trigger below as a **singleton** next to its own `IContextSwitch`, all with initial state `true`, and bundles
them into the singleton `IDatabaseFilters` / `IDatabaseTriggers`.

## Filters and triggers

Both are the same primitive: an `IContextSwitch` (see `Gachnang.Core.Domain.Shared`) behind a *named marker interface*.
The marker is the identity, the switch is the state, and `GachnangDbContext` is the only place where the state has an
effect. Splitting them this way is what lets a domain declare audit behaviour without a persistence reference.

| Kind    | Marker                                                                                                                                  | Reacts to the interface(s)           | Effect in `GachnangDbContext`                                                                       |
| ------- | --------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------ | --------------------------------------------------------------------------------------------------- |
| Filter  | `IDatabaseFilterForSoftDelete`                                                                                                          | `ISoftDelete`                        | Adds `!entity.IsDeleted` to the global query filter.                                                  |
| Filter  | `IDatabaseFilterForOwnedByTenant`                                                                                                       | `IOwnedByTenant`                     | Adds `entity.TenantId == AuthenticationState.TenantId`.                                               |
| Filter  | `IDatabaseFilterForOwnedByUser`                                                                                                         | `IOwnedByUser`                       | Adds `entity.UserId == AuthenticationState.UserId`.                                                   |
| Trigger | `IDatabaseTriggerForHasCreationTime`, `...ForHasCreator`, `...ForHasLastModificationTime`, `...ForHasLastModifier`, `...ForHasDeleter` | `IHas*Time*`, `IHas*` id markers     | Fills the audit columns on `Added` / `Modified` / `Deleted` entries, from `TimeProvider` and `IAuthenticationState`. |
| Trigger | `IDatabaseTriggerForHasConcurrencyToken`                                                                                                | `IHasConcurrencyToken`               | Maintains `ConcurrencyToken` (also used as HTTP `ETag`).                                              |
| Trigger | `IDatabaseTriggerForSoftDelete`                                                                                                         | `ISoftDelete`                        | Turns a delete into an update of `IsDeleted`.                                                         |
| Trigger | `IDatabaseTriggerForOwnedByTenant`, `...ForOwnedByUser`                                                                                 | `IOwnedByTenant`, `IOwnedByUser`     | Stamps the current tenant / user on inserted rows.                                                    |
| Trigger | `IDatabaseTriggerForHasHistory`                                                                                                         | `IHasHistory<TKey>`                  | Writes an `IHistoryEntry<TKey>` row per change.                                                       |

Filters scope **reads**, triggers act on **writes**, and both can be switched off for one block with
`using (unitOfWork.DatabaseFilters.OwnedByTenant.Disable()) { ... }`. The rules that keep that safe - including why a
disabled filter must never leak past the block - are in
[CONVENTION.md - Query filters](../../../CONVENTION.md#query-filters-soft-delete-tenant-owner).

`IDatabaseFilters` / `IDatabaseTriggers` expose the whole standard set as properties; `DatabaseFilters` and
`DatabaseTriggers` are the implementations. A module that needs its own filter or trigger adds a matching
`XyzDatabaseFilters : DatabaseFilters` / `XyzDatabaseTriggers : DatabaseTriggers` pair, which is exactly what
`IUnitOfWork<TDatabaseFilters, TDatabaseTriggers>` is generic over.

## Repository contracts

| Contract                                | Adds                                                                                     | Use it when                                              |
| --------------------------------------- | ---------------------------------------------------------------------------------------- | -------------------------------------------------------- |
| `IRepository<TEntity>`                  | `AddAsync`, `AddRangeAsync`, `RemoveAsync`, `RemoveRangeAsync`, `UpdateAsync`, `UpdateRangeAsync`, `GetAllAsync(sortOrder, asNoTracking)` | Base for every aggregate.                                 |
| `IRepository<TEntity, TKey>`            | `GetByIdAsync`, `GetByIdsAsync`                                                           | The entity implements `IEntity<TKey>`.                    |
| `IPagedAndFilteredRepository<TEntity, TRequest>` | `GetPagedListAsync(TRequest?)` -> `PagedResult<TEntity>`                              | The module has its own request type with extra filters.   |
| `IPagedRepository<TEntity>`             | Same, with the plain `PagedRequest`                                                       | A list endpoint that only pages and sorts.                |
| `IConcurrencyTokenRepository<TEntity>`  | `GetMaxConcurrencyTokenAsync()`                                                           | ETag/`If-None-Match` support for collections.             |
| `IHistoryRepository<TEntity, TKey>`     | `GetHistoriesByIdAsync(id, request?)`, `GetHistoriesAsync(request?)` -> `PagedResult<IHistoryEntry<TKey>>` | The entity implements `IHasHistory<TKey>`.                |

Write methods return `ValueTask` because they only stage the change - nothing goes to the database until the unit of
work commits. Reads return `Task`. `GetAllAsync` takes an `OrderString?` and an `asNoTracking` flag, `GetByIdAsync` and
`GetByIdsAsync` only the `asNoTracking` flag, all defaulted (`null`, `false`). A module declares `IUserRepository : IRepository<User, UserId>` in its `Domain`
project and implements it in `Persistence` on top of `Repository<TDbContext, TEntity, TKey>` - the pattern used
throughout `Gachnang.Auth`. See [CONVENTION.md - Domain objects and Repository Pattern](../../../CONVENTION.md#domain-objects-and-repository-pattern).

## Unit of work

```csharp
public interface IUnitOfWork<out TDatabaseFilters, out TDatabaseTriggers>
    where TDatabaseFilters : class, IDatabaseFilters
    where TDatabaseTriggers : class, IDatabaseTriggers
{
    TDatabaseFilters DatabaseFilters { get; }
    TDatabaseTriggers DatabaseTriggers { get; }
    ICache Cache { get; }
    Task<IAsyncDisposable> BeginAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
    void AfterCommit(Func<CancellationToken, Task> func);
    void AfterRollback(Func<CancellationToken, Task> func);
}
```

One unit of work across the database and the cache: the database is saved first and the cache is flushed only after that
succeeded - see
[Gachnang.Core.Persistence - Unit of work](../Gachnang.Core.Persistence/README.md#unit-of-work-what-happens-behind-the-scenes)
for what is and is not a database transaction. `AfterCommit` is where work that must not run when the save is lost gets
queued. `IUnitOfWork` (non-generic) is the base pair `IUnitOfWork<IDatabaseFilters, IDatabaseTriggers>`;
a module uses its own derived interface. Scope rules, and why a second `BeginAsync` in the same scope throws, are in
[CONVENTION.md - Unit of Work](../../../CONVENTION.md#unit-of-work).

## Multi-language helper

`MultiLingualObjectExtensions.FindTranslation<TTranslation>(...)` resolves the translation to read or write for a
`CultureCode` on an `IMultiLingualObject<TTranslation>` entity, so entities do not each hand-roll the "current culture,
fallback culture, anything" lookup.

## Used by

`Gachnang.Core.Persistence` (which implements everything declared here) and every module's `Domain` project -
`Gachnang.Auth.Domain` and `Gachnang.UrlShortener.Domain` declare their repository interfaces on these contracts.

## TODOs

- [ ] Put count reads on `IRepository<TEntity>`. The contract does not offer `CountAsync`.
- [ ] Implement the history plumbing once. `IHistoryRepository<TKey, TEntity>` is a core contract, but each repository supplies its two members as its own one-line delegation to the history helper - 30 times over in the Auth module.
  - Why: a repository that forgets the interface simply has no audit trail, and the compiler says nothing; providing the members on the core `Repository` makes history the default instead of per-entity work a module can skip.
- [ ] Test the filter and trigger registration. `AddGachnangCoreDomain`, the filter markers and the trigger markers have no test beyond the multilingual lookup.
  - Why: these are the switches that turn security behaviour off for a whole unit of work, and the rules around them (idempotent registration, the shared switch state, resetting in a `finally`) are written down in [CONVENTION.md](../../../CONVENTION.md); a test is the only thing that keeps a module from leaving a filter disabled after a migration.
