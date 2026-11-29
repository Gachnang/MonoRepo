# Gachnang.Core.Persistence

_EF Core made to obey the domain: audit triggers, query filters, one unit of work over database and cache._

This project implements what [Gachnang.Core.Domain](../Gachnang.Core.Domain/README.md) only declares. A module's
`Persistence` project derives from the types here - its own `DbContext`, its repositories, its unit of work - and gets
the whole audit/filter/transaction behaviour without repeating it.

## How to use

```csharp
services
    .AddGachnangCorePersistence()                     // chains AddGachnangCoreDomain(), binds DbContextMigrationOption
    .AddGachnangDbContext<AuthDbContext, IAuthDatabaseFilters, IAuthDatabaseTriggers>(...);
```

| Registration                                          | What it does                                                                       |
| ----------------------------------------------------- | ---------------------------------------------------------------------------------- |
| `AddGachnangDbContext<TDbContext>(optionsAction?, contextLifetime = Scoped)` | `AddDbContextFactory<TDbContext>` + scoped `GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers>` + scoped `TDbContext` resolved from that factory, then `AddDbContextMigrator<TDbContext>()` and `AddDbContextHealthCheck<TDbContext>()`. |
| `AddGachnangDbContextPool<TDbContext>(optionsAction?, poolSize = byte.MaxValue)` | Identical, but with `AddPooledDbContextFactory<TDbContext>` so EF pools the contexts. Both module hosts (`Auth`, `UrlShortener`) register through the pooled variant. |

Both have a `<TDbContext, TDatabaseFilters, TDatabaseTriggers>` overload for a module that extends the filter/trigger sets;
the two-parameter form is a shortcut for `IDatabaseFilters, IDatabaseTriggers`. The context is **always** registered
scoped and always created through `GachnangScopedDbContextFactory`, pooled or not.

`AddDbContextMigrator<TDbContext>` registers the migrator as a singleton **and forwards it as `IHostedService`** - so any
call to these extensions starts a migration on host startup, subject to `DbContextMigrationOption.MigrateOnStartup`.
`AddDbContextHealthCheck<TDbContext>` adds the check to `AddHealthChecks()` **named after the context type**
(`typeof(TDbContext).Name`) and forwards it as `IHealthCheck`.

`DbContextMigrationOption` binds from the configuration section `DbContextMigrationOption`: `MigrateOnStartup` (default
`true`), `RetryMigration` (default `true`), `RetryMigrationInSeconds` (default `10`).

## `GachnangDbContext<TDatabaseFilters, TDatabaseTriggers>`

Registering a `GachnangDbContext` yourself is not supported by these helpers: the factory is what wires the scoped
instance to the filters, triggers and the ambient state. `AddDbContextMigrator` and `AddDbContextHealthCheck` stay public
for a host that genuinely registers its own context.

The base context. It resolves its services from `ServiceProvider` instead of constructor injection - `TimeProvider`,
`IGuidGenerator`, `IAuthenticationState`, `IActivityState`, `DatabaseFilters`, `DatabaseTriggers` - because a module
context is created by EF, not by the container.

**On save** (`SaveChanges`/`SaveChangesAsync`) it runs `ApplyDatabaseTriggersBeforeSave` over the changed entries:
entity key generation, concurrency token, creation/last-modification times, creator/last-modifier/deleter, tenant and
user ownership, soft delete (a `Delete` becomes an `Update` of `IsDeleted`) and the `IHasHistory<TKey>` history row.
Every step checks its switch first, so `unitOfWork.DatabaseTriggers.HasCreator.Disable()` really does skip it.

**On model creation** it builds one global query filter per entity type through `CreateFilterExpression<TEntity>` and
`AndAlsoFilterExpression`, combining the `ISoftDelete`, `IOwnedByTenant` and `IOwnedByUser` predicates with
`!IsEnabled || <predicate>` - so a disabled switch widens the filter back to everything, and the check runs per query
rather than being baked in once at model build. A module adds its own by overriding `CreateFilterExpression<TEntity>` and
combining with `AndAlsoFilterExpression` - pass your own expression as `leftExpression` and the incoming
`previousExpression` as the right one, because `AndAlsoFilterExpression` throws an `ArgumentException` when
`leftExpression` is null but `rightExpression` is set. The reflection-based `CreateFilterExpressionInvoker` exists so those
overrides keep being called. Model building happens once per context type, which is why `DbContextMetadata` /
`DbContextMetadataAccessor` cache the derived information (entity keys, history types) instead of recomputing it.

`ConcurrencyTokenBigIntInterceptor` (a `DbCommandInterceptor`) rewrites the `UPDATE`/`INSERT` it passes through so the
`ConcurrencyToken` of an `IHasConcurrencyToken` entity is set by the database instead of the client - the value is
`GenerateDbValue`, `DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())`. Client-side generation would break under
clock drift between application servers, so the token has to come from the server; SQL `rowversion` is not used because it
applies database-wide while the token only needs to be per table.

## Unit of work: what happens behind the scenes

`UnitOfWork<TDbContext, TDatabaseFilters, TDatabaseTriggers>` implements
`IUnitOfWork<TDatabaseFilters, TDatabaseTriggers>` and holds the module's `DbContext` plus `ICacheTransaction`. It is
**not thread-safe**, exactly like `DbContext`. `UnitOfWork<TDbContext>` is the shorthand for the standard filter and
trigger sets.

`BeginAsync`:

1. Throws `InvalidOperationException` when the unit of work is already `Open` - there is one unit of work per DI scope.
2. Throws when `DbContext.ChangeTracker.HasChanges()` - staged writes from before the transaction would otherwise be
   committed by someone else's transaction.
3. Opens the cache transaction, sets `State = Open` and captures
   `DbContext.Database.CreateExecutionStrategy()`.
4. Returns an `IAsyncDisposable` (`AsyncDisposeAction`) whose disposal rolls back if the state is still `Open`.

`CommitAsync`:

1. Saves through the captured execution strategy, so transient faults are retried by the provider's own policy.
2. `DbUpdateConcurrencyException` is converted to `throw new ProblemException(ConcurrencyProblem.Instance, inner)` -
   application code that knows nothing about EF still sees the core problem model. Any other `DbUpdateException`
   (constraint violation, deadlock) propagates unchanged.
3. Flushes the cache transaction **after** the database commit, with `CancellationToken.None`. A failing cache flush is
   logged and swallowed: the database is already committed and cannot be undone, so the cached entries stay stale until
   they expire on their own.
4. Runs the `AfterCommit` callbacks, each individually guarded - one throwing does not skip the others, and none of
   them can fail an already committed transaction.

`RollbackAsync` rolls the cache back, clears the change tracker and runs the `AfterRollback` callbacks. Committing
clears the pending rollback callbacks and vice versa. `State` is a `UnitOfWorkState` (`Closed`, `Open`, `Committed`,
`RolledBack`, `Disposed`); committing or rolling back twice throws until the `BeginAsync` result has been disposed.

The reason the cache is part of the transaction at all: a cache entry invalidated before the database commit would let
a concurrent read repopulate it from uncommitted state.

## Repository base

`Repository<TDbContext, TEntity, TDatabaseFilters, TDatabaseTriggers>` and
`Repository<TDbContext, TEntity, TKey>` implement the contracts of `Gachnang.Core.Domain`:

| Member                                                             | Notes                                                                                                     |
| ------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------- |
| `GetQueryable(bool asNoTracking = false)`                          | The single entry point for reads; global query filters apply here.                                          |
| `GetWithLocalChangesAsync(...)`, `GetFirstOrDefaultWithLocalChangesAsync(...)` | Reads the database **and** the change tracker, so a query right after an `AddAsync` in the same unit of work sees the staged entity. |
| `ApplyNavigationProperties(query, ...)`                            | `virtual`, the place where a module repository adds its `Include`s.                                         |
| `ApplyOrder(query, OrderString?)`                                  | Turns the `OrderString` of a request into a LINQ order; overridden where the sortable set is restricted.   |
| `GetDbSet()`                                                       | `virtual`, for entities reached through a special set.                                                      |

Everything is `virtual` on purpose: a module repository is expected to override, not to reimplement.

## Query helpers

`QueryableExtensions` is what most module repositories actually use: `PageBy`, `PageAndOrderBy`, `GetPagedResultAsync`,
`WhereIf` (conditional filter without an `if` block around the query), `OrderBy(OrderString?)`, `IsOrdered`,
`GetMaxConcurrencyTokenAsync`. `EntityTypeBuilderExtensions` adds `ConfigureEntity`, `ConfigureStronglyTypedIds` and
`HasStronglyTypedIdConversion`, which map the strongly typed id structs to their provider column type so `dotnet ef`
does not see an unsupported property. `DbSetExtensions.FindEntityLocallyAsync` and `EntityEntryExtensions.GetIsModifiedBasedOnValue`
work on tracked state, `ExpressionExtensions.HasOrderingMethods` detects whether an `IQueryable` expression already
carries an order-by (what `IsOrdered` is built on).

`GetPagedResultAsync` and `GetPagedResultDescendingAsync` take a `fallbackOrder` expression, used when the request carries
no sort order. `GetMaxConcurrencyTokenAsync` also has a two-source (`TSourceOne, TSourceTwo`) form - for a projection over
a join whose concurrency token comes from the principal entity.

`DatabaseFacadeExtensions.GetModelDifferences()` / `ToDescription()` return the pending `MigrationOperation` list - the
way a migrator can report what a context expects that the database does not have yet.

## Design-time and factories

`GachnangDesignTimeDbContextFactory` is the base a module uses so `dotnet ef migrations add` can construct its context
without running the host. `GachnangScopedDbContextFactory` hands out the context of the current DI scope to code that
cannot take a dependency on the context type itself. `HasHistoryHelper` / `EntityKeyHelper` and their metadata
interfaces carry the per-entity-type information both the trigger pipeline and the history writer need.

## Used by

Every module's `Persistence` project (`Gachnang.Auth.Persistence`, `Gachnang.UrlShortener.Persistence`) and, through
them, the module `Application` projects and the servers that host them.

## TODOs

- [ ] Fill the empty concurrency test. `Core/Tests/Gachnang.Core.Persistence.Tests/Integration/UnitOfWorks/UnitOfWorkTests.cs:186` - `CommitAsync_ShouldThrow_ConcurrencyProblem_Async` exists with a body of `// TODO`.
  - Why: turning `DbUpdateConcurrencyException` into a concurrency problem is why the core does not use EF's own concurrency handling, and it is the only source of a 409 in the pipeline; nothing proves that a commit with a stale token still fails.
- [ ] Test `Contexts/ConcurrencyTokenBigIntInterceptor.cs`. The SQL rewrite of INSERT and UPDATE has no test.
  - Why: it runs on every write of every entity of every module, and a broken rewrite writes a wrong token or mangles the statement, which surfaces as a lost update nobody can reproduce rather than as an error.
- [ ] Test the commit-callback contract. `AfterCommit` and `AfterRollback` (each callback guarded on its own, pending entries cleared on the opposite transition) and the swallowed cache flush failure are uncovered.
  - Why: these rules decide whether an invalidation runs for data that was rolled back and whether one throwing callback cancels the rest; all of it is promised by this README and none of it is enforced.
- [ ] Make the context pool size configurable. `AddGachnangDbContextPool` defaults to `byte.MaxValue` pooled contexts (`Extensions/ServiceCollectionExtensions.cs:86`) and no host can set it from configuration.
  - Why: 255 pooled contexts, each holding a connection, is a guess that fits neither a small module host nor a busy one, and changing it today means editing every host that registers a context.
- [ ] Surface schema drift. `GetModelDifferences` is only used by `Contexts/DbContextMigrator.cs` and the test framework.
  - Why: a model that no longer matches the database is discovered today by the first failing query; reporting it at startup turns it into a deploy failure, which is the difference between a bad pod and a bad page.
