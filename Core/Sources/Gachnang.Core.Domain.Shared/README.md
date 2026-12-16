# Gachnang.Core.Domain.Shared

_The vocabulary every other project speaks: markers, results, problems, identity contracts._

This is the leaf of the dependency graph - it references no project at all, only the `StronglyTypedId` source
generator. Anything that must be nameable from the domain, from an API contract and from a client without dragging
persistence or ASP.NET along belongs here. It contains **contracts and value shapes, no behaviour that touches the
outside world**: no database, no HTTP, no cache implementation.

Layer position and the rules for which layer a type belongs in are in
[CONVENTION.md - Layer structures](../../../CONVENTION.md#layer-structures); the marker interfaces below are covered by
[CONVENTION.md - Domain objects - Interfaces from Core.Domain.Shared](../../../CONVENTION.md#domain-objects---interfaces-from-coredomainshared).

## Contents

| Area             | Key types                                                                                                                     | What it gives the rest of the solution                                                                                   |
| ---------------- | ----------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| `Entities`       | `IEntity<TKey>`, `ISoftDelete`, `IHasConcurrencyToken`, `IOwnedByTenant`, `IOwnedByUser`, `IHasCreationTime`, `IHasCreator`, `IHasLastModificationTime`, `IHasLastModifier`, `IHasDeletionTime`, `IHasDeleter`, `IHasHistory<TKey>`, `IHistoryEntry<TKey>` | The audit and ownership vocabulary. A domain entity declares what it is by implementing these; persistence and query filters react to the declaration. |
| `Types`          | `Result<TValue, TProblem>`, `OrderString`                                                                                     | The return type of every service method and the sort expression used by paged requests.                                 |
| `Problems`       | `Problem`, `IProblem`, `NotFoundProblem`, `ValidationProblem`, `UnauthorizedProblem`, `ForbiddenProblem`, `ConcurrencyProblem`, `ProblemException` | The failure half of `Result`. Serialises polymorphically, which is what lets a client rebuild the concrete problem.       |
| `StronglyTypedIds` | `UserId`, `TenantId`, `HistoryId` (`Template.Guid`), `CultureCode` (`Template.String`, with `De`, `It`, `Fr`, `En`)             | No two ids are interchangeable at compile time.                                                                          |
| `Identity`       | `IAuthenticationState`, `ICurrentUserRightsProvider`, `AuthenticationStateValue`, `GachnangClaimTypes`, `GachnangScopes`, `GachnangRoles` | Who the caller is and whether a right is granted - as interfaces, so implementations live in a higher layer.              |
| `Caching`        | `GachnangCacheTags`                                                                                                           | Cache tag names shared between the core and modules; `AuthRights` is the tag Auth uses to invalidate right-related entries. |
| `Context`        | `IContextValue<TValue>` / `ContextValue<TValue>`, `IContextSwitch<TSwitch>` / `ContextSwitch<TSwitch>`                        | Ambient, async-flow-aware values (the authentication state) and switches (query filters), changed with `using` blocks.    |
| `Pagination`     | `PagedRequest` (`Skip` 0, `Take` 50, `SortOrder`), `PagedResult<TData>` (`Data`, `TotalCount`)                                 | The one paging shape all list endpoints use.                                                                              |
| `Localization`   | `Language`, `LocalizationConsts`, `IMultiLingualObject<TTranslation>`, `IObjectTranslation`                                     | Translatable entities; default culture `de`, available `de`, `it`, `fr`, `en`.                                            |
| `Disposables`    | `DisposeAction`, `AsyncDisposeAction`                                                                                         | The rollback tokens returned by `Change`, `Enable` and `Disable`.                                                          |
| `Extensions`     | `ClaimsPrincipalExtensions`, `ObjectExtensions`, `SoftDeleteExtensions`, `CollectionExtensions`, `AsyncEnumerableExtensions`, `TypeExtensions`, `StringExtensions` | Claim reading (`GetUserId`, `GetTenantId`, `GetRoles`, ...) shared by every authentication-state implementation, plus the weak-reference "already registered" guard used by the `AddGachnangCore*` methods. |

## Markers are a contract with the persistence layer

`ISoftDelete`, `IOwnedByTenant`, `IOwnedByUser`, `IHas*Time*` and `IHasConcurrencyToken` declare nothing about *how*
they are honoured. `Gachnang.Core.Persistence` reads them to build global query filters and to fill audit columns, and
the API layer uses `ConcurrencyToken` as the HTTP `ETag`. Implementing the interface is therefore not documentation:
it changes what SQL every query for that entity gets. Consequences and the escape hatches are in
[CONVENTION.md - Query filters](../../../CONVENTION.md#query-filters-soft-delete-tenant-owner).

`IHistoryEntry<TKey>` is the other direction: it is the row shape a module writes when `IHasHistory<TKey>` on an
aggregate asks for change history, and it records `TraceId`, `SpanId` and `ParentId` so an entry can be traced back to
the request that caused the change.

## `Result<TValue, TProblem>` in one screen

- Implicitly constructed from either side: `return user;` is success, `return new NotFoundProblem(...);` is failure. No
  wrapper calls.
- Check `IsSuccess` / `IsFaulted`, then read `Value` or `Problem`.
- Reading `Value` on a faulted result **throws**, and the order of the checks matters: an `Exception` in `TProblem` is
  wrapped in `InvalidOperationException("The result is faulted.", e)`, a `Problem` in `TProblem` rethrows as
  `ProblemException(problem)`, anything else throws `InvalidOperationException($"The result is faulted: {Problem}")`.
  That is deliberate - it turns a forgotten check into a loud failure instead of a `null` travelling through the system.
  Reading `Problem` on a successful result throws `InvalidOperationException("The result is successful.")`.
- `IsSuccess`/`IsFaulted` carry `MemberNotNullWhen`, so a compiler-checked `if (result.IsFaulted) return result.Problem;`
  is enough - the nullability of `Value` and `Problem` follows the flag.

## Ambient state: `ContextValue` and `ContextSwitch`

Both are `AsyncLocal` based, so a change is visible to everything awaited inside the `using` block and reverts on
dispose. `ContextValue<T>.Change` returns the no-op `DisposeAction.Empty` when the value is unchanged;
`ContextSwitch<TSwitch>` takes its identity from the type parameter, which is why several switches can coexist without
names. Register them with `AddContextValue<TValue>()` / `AddContextSwitch<TSwitch>()` from
`Gachnang.Core.Common` instead of constructing them by hand - the registration wires the DI-visible instance.

`IAuthenticationState` extends `IContextValue<AuthenticationStateValue?>`: the same request can be re-run as another user by
changing the value, which is how delegated access and impersonation work. `AuthenticationStateValue` carries both
`ClaimsPrincipalCurrentUser` and the optional `ClaimsPrincipalDelegatedAccess`. The rights methods (`HasRightAsync`,
`GetRightsAsync`, `ValidateRightAsync`) live on `IAuthenticationState`; its implementation fetches rights through
`ICurrentUserRightsProvider` and caches successful results.

## Identity vocabulary

`GachnangClaimTypes`, `GachnangScopes` and `GachnangRoles` are the only place claim names, OAuth scopes and role names
are spelled. `GachnangScopes` additionally maps every custom claim to the scope that must be granted for it to be
issued (`GetScopeByClaim`, `GetClaimsByScope`), so token content and claim reading cannot drift apart.

## Used by

Directly: `Gachnang.Core.Common`, `Gachnang.Core.Application.Contract`, `Gachnang.Core.Domain`. Because those are the
base of the graph, effectively every project in the solution - and each module's `*.Domain.Shared.*` project - sees
these types.

## TODOs

- [ ] Test the shared value types. `OrderString.Parse`, `PagedRequest`/`PagedResult` and `Language`/`CultureCode` have no unit test anywhere in the solution.
  - Why: the order string becomes the `ORDER BY` of every list endpoint of every module, and a segment naming no property is dropped in silence, so a typo today returns an unordered page instead of an error; a test is what pins the contract (sort direction, unknown column, empty segment, case) before more than one module builds on it.
- [ ] Clamp the page size in the core. `PagedRequest.Take` is honoured exactly as the client sent it, and nothing caps it.
  - Why: `?take=1000000` materialises a whole table, and paging is a core promise, so the maximum belongs beside the default of 50 in [Gachnang.Core.Persistence](../Gachnang.Core.Persistence/README.md) rather than in each module, where a forgotten cap is invisible until the query times out.
- [ ] Test the scope table. `GachnangScopes` maps claims to scopes and back, and neither direction has a test; `GetClaimsByScope` has no caller at all.
  - Why: the table decides which claims may enter a token, so an entry pointing a claim at the wrong scope leaks data into a token another audience reads, and no test in the repository would fail.
- [ ] Decide what `GachnangRoles` is for. It declares `System` and `Developer`, and no project in the solution uses either value.
  - Why: role names are a security contract; leaving an unused vocabulary in the shared layer invites a module to grant `GachnangRoles.Developer` while the Auth module issues its own role names, and the two never overlap at check time.
- [ ] Test the shared extension helpers. `SoftDeleteExtensions`, `CollectionExtensions`, `AsyncEnumerableExtensions` and `StringExtensions` are uncovered.
  - Why: the soft-delete helpers decide what a caller is allowed to see after a delete, and a wrong one returns deleted rows to every module at once - the failure is silent data, not an exception.
