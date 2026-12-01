# CONVENTION.md

How the code of this repository is organized: which layer owns which responsibility and how the pieces talk to each
other.
How code and comments are formatted is in [CODE-STYLE.md](CODE-STYLE.md).

The same rules exist as machine-readable review rules, per file pattern, in [.opencodereview/rule.json](.opencodereview/rule.json). Change one, change the other.

## Layer structures

The core and each module are built from the same stack of projects. A project is named `<Owner>.<Layer>` and, when the layer exposes an API surface, `<Owner>.<Layer>.<Audience>` with `Audience` either `Public` or `Private`.
`Owner` is `Gachnang.Core` for the framework or the module name, e.g. `Gachnang.UrlShortener.Application.Contract.Private`.

| Layer                                    | Owns                                                                                                                                     | May reference                                                          |
| ---------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------- |
| `Domain.Shared[.Public\|.Private]`       | The shared shape of the data: the `IX` property interface, `XConsts` limits, the strongly typed `XId`, request/filter value types         | `Gachnang.Core.Domain.Shared`, another `Domain.Shared` of the same module |
| `Application.Contract[.Public\|.Private]` | The service interface `IXService`, the DTOs, the validators, the route constants and the Refit attributes. This project *is* the API       | own `Domain.Shared`, `Gachnang.Core.Application.Contract`, `Gachnang.Core.Api.Shared` |
| `Domain`                                 | Entities, repository interfaces, `I<Module>UnitOfWork`                                                                                     | own `Domain.Shared`, `Gachnang.Core.Domain`                            |
| `Persistence`                            | `<Module>DbContext`, EF mapping, migrations, repository implementations, the unit-of-work implementation                                   | own `Domain`, `Gachnang.Core.Persistence`                              |
| `Application`                            | The `XService` / `XManager` implementations, mappers, meters, jobs, background services                                                    | own `Domain`, `Application.Contract`, `Gachnang.Core.Application`. SHOULD NOT reference own `Persistence`, but sometimes needed like for the Auth module because of dependencies. |
| `Api`                                    | The `[EndpointForRefit<...>]` endpoint classes and the module's API composition (`AddGachnang<Module>Api`, `UseGachnang<Module>Api`)       | own `Application`, `Application.Contract`, `Gachnang.Core.Api`         |
| `ApiClient[.Public\|.Private]`           | The Refit client registration for callers of this module, reached over HTTP instead of a project reference                                 | own `Application.Contract`, `Gachnang.Core.ApiClient`                  |

Rules:

- Dependencies point downwards in the order of the table. A layer never references a layer above it, and nothing in `Domain.Shared`, `Application.Contract` or `Domain` may reference EF Core or ASP.NET - that is what keeps the contracts usable from a client.
  A contract that needs the audience, version or response attributes uses `Gachnang.Core.Api.Shared`, never `Gachnang.Core.Api`.
  Known exception: `Gachnang.Auth.Application.Contract.Private` references `Gachnang.Core.Api` today; it uses nothing from it that `Api.Shared` does not already offer, so narrow it to `Api.Shared` instead of copying it.
- A module MUST NOT reference another module's `Domain`, `Application`, `Application.Contract` or `Persistence`.
  Cross-module work goes through the other module's `Contract.<Audience>` (Based on the application, the implementation of contract is `Application` (Modular-Monolith) or `ApiClient.<Audience>` (Microservices)).
- `Public` is the audience that unauthenticated or end-user traffic reaches, `Private` is administration.
  A `Private` contract may inherit the `Public` one, never the other way round. The `{apiAudience:apiAudience}` route token selects the audience at runtime, see [Endpoints (Refit & EndpointGenerator)](#endpoints-refit--endpointgenerator).
- Only the three surface layers carry an audience suffix. `Application`, `Domain` and `Persistence` stay unsplit
  - A module without internal-only properties has just `Public`: `Domain.Shared.Public`, `Application.Contract.Public`, `ApiClient.Public`
  - A module without public-only properties has just `Private`:`Domain.Shared.Private`, `Application.Contract.Private`, `ApiClient.Private`
- Every layer registers its own services through a static `ServiceRegistration<Owner><Layer>` class with an
  `Add<Owner><Layer>(this IServiceCollection)` extension that chains the layers below it. A host then calls the registrations for the layers it needs and never wires services one by one.
- Project plumbing follows the layer:
  - Class libraries import `Library.props`
  - `Api` projects import `API.props` (it feeds the referenced assemblies' XML documentation to the endpoint generator)
  - Executable hosts import `Server.props`
  - Tests import `Test.props`
  - Blazor projects `UI.props`
  - All of them import `Common.props` (analyzers, documentation file).
  - Package versions belong to `Directory.Packages.props`; a project reference carries no `Version`.

## Result-Pattern with Problem

The result-pattern is a way to handle problems and exceptions in a consistent way and allows to differentiate between
expected problems (400: Validation, not found, etc) and unexpected errors (500: Internal Server Error).
We do not want to throw exceptions for expected problems, as they are not really exceptional and can be handled in a
more elegant way. Instead we want to return a Result object that contains the information about the problem and the data
if the operation was successful.

At least the exposed service interfaces inside `Application.Contract` MUST return a `Result<T, Problem>` object, where
`T` is the type of the data that is returned if the operation was successful.
In the `API` layer, the controllers MUST return a `ProblemDetails` class when the operation was not successful, this
allows for a consistent error handling and allows the client to easily understand what went wrong.

Flows that intentionally run without authorization (token based password reset, e-mail confirmation) MUST answer an
unknown subject with the same problem as a known one. A status difference such as 404 versus 200 turns the endpoint into
an enumeration oracle over user ids and lets a caller probe account state.

## Service versus Manager implementation

### Service

The `IXService` interfaces in the `Application.Contract` layer MUST be implemented in the `Application` layer, the
implementation SHOULD be done in a separate class, e.g. `XService`, that implements the `IXService` interface.

The `XService` MUST have boilerplate code to check for access rights, validate the input parameters, starting UoW and
map the results from the domain objects to the DTOs or vice versa.
This is because we could call the implementation from different entry points, e.g. from the API layer or from other
services, and we want to ensure that the access rights and validation are always checked regardless of the entry point
=> Application Layer is in charge for the access rights and validation.

### Manager

The `IXManager` interfaces in the `Application` layer MAY be implemented, but MUST be placed in the `Application` layer.
The `IXManager` MUST have the same methods as the `IXService` with the difference of using the real domain objects
instead of the DTOs and without the boilerplate code for access rights, UoW and validation; this allows for a clear
separation of concerns and allows for more complex interactions inside the `Application` layer.
The `XManager` can for example also be used by other internal services, this allows for code reuse without the
boilerplate like access checks and validation.

An invariant of the data itself - graph consistency, derived rows that must be recomputed, cache invalidation of what
just changed - belongs in the manager, not in one convenient caller. Managers are reached from entry points that never
pass through a service (migrators, background workers, other modules), so a rule enforced only by the first caller is
silently bypassed by the second.

### With or without Manager

There are two cases to implement the service interface:

- **Only the `XService` with the business logic**

  The `IXManager` and `XManager` will not exist and the `XService` will contain all the business logic, this is the
  simplest way to implement the service interface and is suitable for simple use cases.
- **The `XService` without any business logic calling the `XManager` with the business logic**

### Example

For example, the `IUserService` interface in the `Application.Contract` layer would look like this:

```csharp
public interface IUserService
{
    /// <summary>Creates a new user.</summary>
    /// <param name="userCreateDto">The user to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<UserDto, Problem>> CreateAsync(UserCreateDto userCreateDto, CancellationToken cancellationToken = default);
    ...
}
```

The `UserService` implementation in the `Application` layer would look like this:

```csharp
internal sealed class UserService : IUserService
{
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<UserService> _logger;
    private readonly UserCreateDtoValidator _userCreateDtoValidator;
    private readonly IUserManager _userManager;
    private readonly IUserUnitOfWork _unitOfWork;

    public UserService(
        IAuthenticationState authenticationState,
        UserCreateDtoValidator userCreateDtoValidator,
        IUserManager userManager,
        IUserUnitOfWork unitOfWork,
        ILogger<UserService> logger)
    {
        _authenticationState = authenticationState;
        _userCreateDtoValidator = userCreateDtoValidator;
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<UserDto, Problem>> CreateAsync(UserCreateDto userCreateDto, CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(AuthRights.UserRights.Create, cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _userCreateDtoValidator.ValidateServerAsync(
            userCreateDto,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // act
        User user = UserMapper.ToEntity(userCreateDto);

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            Result<User, Problem> createUserResult = await _userManager.CreateUserAsync(user, cancellationToken);
            if (createUserResult.IsFaulted)
            {
                return createUserResult.Problem;
            }

            user = createUserResult.Value;

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("User with id {UserId} got created", user.Id.Value);
        return UserMapper.ToDto(user);
    }

    ...
}
```

While the `IUserManager` and `UserManager` implementation in the `Application` layer contains the business logic and
manages repository:

```csharp
internal sealed class UserManager : IUserManager
{
    ...

    /// <inheritdoc />
    public async ValueTask<Result<User, Problem>> CreateUserAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        user.NormalizedUserName = _normalizer.NormalizeName(user.UserName);
        return await _unitOfWork.Users.AddAsync(user, cancellationToken);
    }

    ...
}
```

## Endpoints (Refit & EndpointGenerator)

How the pieces are registered and served - `AddGachnangCoreApi`, `AddRefitEndpoints`, `MapRefitEndpoints`, `UseGachnangCoreApi`, the Swagger documents - is in [Core/Sources/Gachnang.Core.Api/README.md](Core/Sources/Gachnang.Core.Api/README.md).
This section stays the rule book for writing the contract.

Endpoints are defined once as a Refit-style service interface and reused on both sides:

- **Client**: the same interface is registered as typed REST client with `AddGachnangCoreRefitClient<IXxxService>(...)`
  in the module's `ApiClient` project; Refit generates the HTTP client implementation.
- **Server**: the incremental source generator `Gachnang.Core.Api.EndpointGenerator` reads the interface and generates
  ASP.NET Core minimal API endpoints (route mapping, model binding, OpenAPI metadata) plus the DI registration.

Reference example: `Core/Tests/Gachnang.Core.Api.EndpointGenerator.Tests/TestData/Input/IExampleService.cs` and its
endpoint implementation `ExampleServiceEndpoints.cs`.

### Service interface (the contract)

The `IXService` interface lives in the module's `Application.Contract` layer. Follow the Result-Pattern: exposed
methods MUST return `Result<T, Problem>`.

- Route: Refit HTTP method attributes (`[Get]`, `[Post]`, `[Put]`, `[Patch]`, `[Delete]`) whose template starts with
  `ApiConsts.ApiBaseRoute` (= `/api/{apiAudience:apiAudience}`) and continues with the module name and the resource
  group: `/api/{apiAudience:apiAudience}/auth/users/{userId:Guid}`. The module segment is what the gateway routes on, a
  route without it is unreachable through the gateway. A version is never added - a route without one is version 1 and a
  versioned group writes the literal itself (`.../v2/...`), see [ApiConsts](Core/Sources/Gachnang.Core.Api.Shared/README.md#route-constants).
- The interface owns its paths. Group and sub path are `private const string` members of the interface that declares
  them (`const string GroupName = ApiConsts.ApiBaseRoute + "/auth/users";`), never a static route-const class shared
  between contracts: a shared class is where two interfaces drift apart on one path while both compile.
- `IXxxServiceApi` twins of a service interface are forbidden: the service interface IS the Refit contract, implemented
  by the Application layer on the server and by Refit's generated client in the `ApiClient` layer.
- A list that travels in the query string is an array (`[Query] string[] names`, sent as `?names=a&names=b`). That form
  binds to an array and to nothing else: every list interface (`List`, `IList`, `IReadOnlyList`) throws while the endpoint
  is built and an unattributed `IEnumerable<string>` arrives empty without an error, see
  [Core.Api - Parameter binding](Core/Sources/Gachnang.Core.Api/README.md#parameter-binding).
- A `GET` whose aggregate exposes a `GetMaxConcurrencyToken<X>Async` is wrapped in `httpContext.HandleEtagAsync` with that
  token, in the endpoint class, not in the service: the token is the cache validator and a matching `If-None-Match` answers
  `304` before the service runs. A read that no single token validates stays untagged and says why, see
  [Core.Api - When to use it](Core/Sources/Gachnang.Core.Api/README.md#when-to-use-it).
- `[MapApiAudience(ApiAudience.Public)]` / `(ApiAudience.Private)` restrict the audience route segment;
  `[WithTags("X")]` groups the OpenAPI docs.
- Audience restriction is opt-in and metadata driven: `ApiAudienceMiddleware` rejects a request only when the endpoint
  carries audience metadata, so an interface without `[MapApiAudience]` answers on every audience route. Each declared
  audience turns into one `HasApiAudience(...)` call in the generated `*Endpoints.g.cs`, which is where to look to
  confirm what an interface actually exposes.
- Response metadata: `[ProducesResponse<T>(201)]` (default 200), `[ProducesProblem(404)]`, `[ProducesValidationProblem]`.
- Parameter binding is derived from the Refit parameter attributes:
  - name matches a `{...}` route segment (or `[AliasAs("x")]`) => `FromRoute`
  - `[Body]` => `FromBody`; `[Header("X-...")]` => `FromHeader`
  - `[Query]` simple type => `FromQuery`; `[Query]` object => `[AsParameters]` (each property becomes a query key)
  - `[Multipart]` methods: file parts (`StreamPart`, `ByteArrayPart`, `FileInfoPart`, `Stream`, `byte[]`, `FileInfo`)
    are read from `HttpRequest.Form.Files` by the generated code, non-file fields bind via `FromForm`
- `[AliasAs("x")]` renames the bound parameter (route/query/multipart field name).
- The `CancellationToken cancellationToken = default` parameter is dropped from the generated endpoint; the endpoint
  implementation passes `httpContext.RequestAborted` to the application service.
- XML doc comments on interface methods/parameters flow into the OpenAPI documentation (`HasXmlComment`), see
  [CODE-STYLE.md](CODE-STYLE.md#xml-documentation-comments).

### Endpoint implementation (the server side)

In the module's `{Module}.Api` project create a sealed class decorated with `[EndpointForRefit<IXxxService>]`. The
generator produces `IXxxServiceEndpoints`; the class implements it:

```csharp
[EndpointForRefit<IExampleService>]
internal sealed class ExampleServiceEndpoints : IExampleServiceEndpoints
{
    public async Task<IResult> GetExampleAsync(HttpContext httpContext, int id)
    {
        IExampleService service = httpContext.RequestServices.GetRequiredService<IExampleService>();
        JsonSerializerOptions options = httpContext.RequestServices.GetRequiredService<JsonSerializerOptions>();
        return (await service.GetExampleAsync(id, httpContext.RequestAborted)).ToOkResult(options);
    }
    ...
}
```

Each method takes `HttpContext` first, then the bound parameters (no `CancellationToken`, no Refit attributes), resolves
the application service from DI and maps the result with `ToOkResult(options)` / `ToCreatedResult(options)`.

### Wiring

- The module's Api registration chains `.AddRefitEndpoints()` (registers generated endpoint classes) - see
  `ServiceRegistrationAuthApi`.
- The server/program maps them with `routeBuilder.MapRefitEndpoints()` inside the module's `MapGachnangXxxApi(...)`
  extension.
- `MapRefitEndpoints` returns the convention builders keyed by endpoint class; audience/version OpenAPI documents are
  built from the route by `UseGachnangCoreApi()`.

## Unit of Work

What happens inside a commit - execution strategy, cache ordering, the callbacks, failure behaviour - is in [Core/Sources/Gachnang.Core.Persistence/README.md](Core/Sources/Gachnang.Core.Persistence/README.md).
This section is the rule book for using it.

The unit of work, or in short UoW, wraps all write-operations in a transaction. This currently includes

- Entity Framework Core, calling `DbContext.SaveChangesAsync`
- Caching, calling `ICache.SaveChangesAsync`

### Implementation

Each module SHOULD implement their own interface extending
`Gachnang.Core.UnitOfWorks.IUnitOfWork<TDatabaseFilters, TDatabaseTriggers>`, the base class
`Gachnang.Core.UnitOfWorks.UnitOfWork<TDatabaseFilters, TDatabaseTriggers>` SHOULD be implemented. The class SHOULD have
all repositories added to allow easy access to the repositories.

### Usage

The implementation of services `XService` MUST have boilerplate code like the start and committing of UoW. That includes
other services like background-worker.
The implementation of managers `XManager` only use the UoW to access filters, triggers, repositories and cache.
See [Service versus Manager implementation](#service-versus-manager-implementation).

Scope binding:

- A whole unit of work is bound to the current dependency injection scope, not only its `ICacheTransaction`: the scoped
  `DbContext` it commits and rolls back belongs to that same scope, so everything written through the scope is saved or
  discarded as one unit.
- There is exactly one unit of work per scope. `BeginAsync` therefore throws when a unit of work is already open in the
  current scope - a service that needs another service's work inside its transaction calls its manager instead of
  beginning a second one.
- Multiple units of work require multiple scopes (create an own `IServiceScope` per parallel or independent operation),
  never several unit-of-work instances inside one scope: they share the scope's cache transaction, so rolling back one
  discards the buffered cache changes of the others.

## Query filters (soft delete, tenant, owner)

Reads are scoped automatically by global EF query filters built in `GachnangDbContext.CreateFilterExpression`
(`Core/Sources/Gachnang.Core.Persistence/Contexts/GachnangDbContext.cs`) for `ISoftDelete`, `IOwnedByTenant` and
`IOwnedByUser`. A module extends that set by overriding the same method in its own DbContext; a filter may cover
entities that do not implement any of those interfaces. Example, `AuthDbContext.CreateFilterExpression`
(`Modules/Gachnang.Auth/Sources/Gachnang.Auth.Persistence/Contexts/AuthDbContext.cs`) scopes every user through its
memberships:

```csharp
!DatabaseFilters.OwnedByTenant.IsEnabled ||
    user.UserTenants.Any(userTenant => userTenant.TenantId == AuthenticationState.TenantId);
```

Rules:

- Service and manager code MUST NOT add its own tenant or soft-delete predicate on top of a filtered read.
- An unscoped read is opt-in only: `_unitOfWork.DatabaseFilters.OwnedByTenant.Disable()` (or `SoftDelete.Disable()`)
  inside a method-scoped `using`, so it cannot leak into later queries of the same request. Used by the anonymous token
  flows.
- To judge whether a read is tenant scoped, check the module DbContext override, not only the entity interfaces. A
  missing `IOwnedByTenant` implementation is not proof of a tenant leak.
- Filters scope reads only, they do not authorize writes: a caller-supplied tenant id still has to be validated against
  `_authenticationState.TenantId` before it is used as the target of a mutation.

## Domain objects and Repository Pattern

A repository is a contract of the domain and an implementation of the persistence layer. It is never registered in the dependency injection container: the module's unit of work exposes its repositories as properties, and a service or manager only ever injects the unit of work.

```csharp
// Modules/Gachnang.UrlShortener/Sources/Gachnang.UrlShortener.Domain/ShortUrls/IShortUrlRepository.cs
public interface IShortUrlRepository : IHistoryRepository<ShortUrl, ShortUrlId>,
    IPagedAndFilteredRepository<ShortUrl, ShortUrlRequest>, IConcurrencyTokenRepository<ShortUrl>
{
    Task<ShortUrl?> GetByShortenedUrlAsync(string shortenedUrl, CancellationToken cancellationToken = default);
}

// .../Gachnang.UrlShortener.Persistence/Repositories/ShortUrlRepository.cs
internal sealed class ShortUrlRepository : HistoryRepository<UrlShortenerDbContext, ShortUrl, ShortUrlId>, IShortUrlRepository

// .../Gachnang.UrlShortener.Domain/IUrlShortenerUnitOfWork.cs
public interface IUrlShortenerUnitOfWork : IUnitOfWork
{
    IShortUrlRepository ShortUrls { get; }
}
```

Rules:

- The interface lives next to the entity in the module's `Domain` project, is named `IXRepository` and is public.
  The implementation lives in the module's `Persistence` project under `Repositories/<Entity>/`, is `internal sealed` and derives from `Repository<TDbContext, TEntity, TKey>` (`Core/Sources/Gachnang.Core.Persistence/Repositories/Repository.cs`).
  An entity with `IHasHistory<TKey>` derives from `HistoryRepository<TDbContext, TEntity, TKey>` (`Core/Sources/Gachnang.Core.Persistence/Repositories/HistoryRepository.cs`) instead; it implements the two history reads, so delegating `GetHistoriesByIdAsync` / `GetHistoriesAsync` to the history helper by hand is a defect.
- Compose the interface from the core contracts instead of re-declaring them:
  - `IRepository<TEntity>` for the writes,
  - `IRepository<TEntity, TKey>` for id lookups
  - `IPagedAndFilteredRepository<TEntity, TRequest>` for list endpoints
  - `IPagedRepository<TEntity>` for a paged list without a filter request, it is `IPagedAndFilteredRepository<TEntity, PagedRequest>`
  - `IConcurrencyTokenRepository<TEntity>` for collection ETags
  - `IHistoryRepository<TEntity, TKey>` for entities with `IHasHistory<TKey>`.
  
  The overview of what each adds is in [Core/Sources/Gachnang.Core.Domain/README.md](Core/Sources/Gachnang.Core.Domain/README.md#repository-contracts).
- Anything else is a query method on the repository (`GetByShortenedUrlAsync` above). A repository does not accept an expression tree from the caller, and `Application` never touches `DbContext`, `DbSet` or `IQueryable` of the entity.
- Write methods return `ValueTask` and only stage the change, reads return `Task`. Nothing reaches the database before `CommitAsync`, see [Unit of Work](#unit-of-work).
- Reads track by default. Pass `asNoTracking: true` on read-only paths; use the base class helpers `GetWithLocalChangesAsync` / `GetFirstOrDefaultWithLocalChangesAsync` when a read has to see the staged writes of the same transaction.
- Override the three extension points of the base class rather than building your own query pipeline:
  - `ApplyNavigationProperties` for the `Include`s
  - `ApplyOrder` for the default ordering (`Repository<TDbContext, TEntity, TKey>` already falls back to `Id` ascending)
  - `GetDbSet` to return the typed `DbSet` property instead of `DbContext.Set<TEntity>()`
- One `DbContext` per module, with its own schema (`UrlShortenerDbContext.Schema`), its own migrations history table (`MigrationsHistoryTable("__MigrationsHistory", Schema)`) and its own connection string (`GetConnectionString("UrlShortenerDbContext")`).
  - Migrations live in the module's `Persistence` project.
  - Mapping is done in `OnModelCreating` through the shared `ConfigureEntity` helper plus the explicit column rules
  - The base context is `GachnangDbContext`, which is what applies the filters and triggers

Adding an entity therefore means:
1. The `IX` interface in `Domain.Shared`
2. The entity in `Domain` with its `XId`
3. The `IXRepository` in `Domain`
4. A `DbSet` and mapping in the module `DbContext`
5. The repository implementation in `Persistence`
6. A property on `I<Module>UnitOfWork` and its lazy implementation
7. Then an EF migration

## Domain objects - Interfaces from Core.Domain.Shared

`Gachnang.Core.Domain.Shared` holds the markers a domain object implements to say what it is.
The declaration is not documentation: the persistence engine reads every one of them and changes the SQL and the written columns accordingly, see [Query filters](#query-filters-soft-delete-tenant-owner) and [Core/Sources/Gachnang.Core.Domain/README.md](Core/Sources/Gachnang.Core.Domain/README.md#filters-and-triggers).

| Marker                            | Implement it when                                                    | What honours it                                                        |
| --------------------------------- | -------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| `IEntity<TKey>`                   | always, for every aggregate                                          | id lookups, `IRepository<TEntity, TKey>`, default ordering                |
| `ISoftDelete`                     | rows must survive a delete                                           | `ISoftDelete` filter on reads, delete turned into an update by the trigger |
| `IOwnedByTenant`                  | the row belongs to exactly one tenant                                | tenant predicate on reads, tenant stamped on writes                        |
| `IOwnedByUser`                    | the row belongs to exactly one user                                  | owner predicate on reads, owner stamped on writes                          |
| `IHasCreationTimeAndCreator`      | always, unless the row is technical                                  | audit columns on creation |
| `IHasLastModificationTimeAndLastModifier` | the row is editable                                          | audit columns on update                                                    |
| `IHasDeletionTimeAndDeleter`      | together with `ISoftDelete`                                          | audit columns on soft delete                                               |
| `IHasConcurrencyToken`            | the row is editable through the API                                  | optimistic concurrency (`Problem` on conflict), the HTTP `ETag`             |
| `IHasHistory<TKey>`               | changes must be traceable per row                                    | a `XHistoryEntries` table written by the history trigger                    |
| `IMultiLingualObject<TTranslation>` with `IObjectTranslation` | the row carries user-facing text | translation lookup through `MultiLingualObjectExtensions.FindTranslation`    |

The single-property markers (`IHasCreationTime`, `IHasCreator`, ...) exist beside the combined ones - use the combined interface when both halves apply, otherwise the single one.

Rules:

- Identifiers are strongly typed structs generated by `StronglyTypedId`, declared in `Domain.Shared` next to the interface they identify: `[StronglyTypedId(Template.Long)] public readonly partial struct ShortUrlId;`.
  A raw `Guid` or `long` MUST NOT appear in an entity, DTO or service signature - the point is that a `TenantId` cannot be passed where a `UserId` belongs.
  Only deviation is Auth module because dependencies require `Guid` for some id, but DTOs use the strongly-typed IDs.
- The `IX` interface in `Domain.Shared` carries only the properties that are allowed to leave the module. The entity implements it and may add internal members; the DTOs implement the same interface too, see [Domain objects - CRUD, DTO and interfaces](#domain-objects---crud-dto-and-interfaces).
- `IHasHistory<TKey>` needs the table: a `XHistoryEntries` entity implementing `IHistoryEntry<TKey>`, a cascade FK to the aggregate and the index on `EntityId`, as `ShortUrlsHistoryEntries` does. `PreviousValues` stores the values before the change as JSON; the current values are on the row itself.
- You MUST add a marker if the entity should implement a property or behaviour. A missing marker is a bug, like property `IsDeleted` without the interface `ISoftDelete` is forbidden.
- `Result<TValue, Problem>`, `PagedRequest` / `PagedResult<TData>` and `OrderString` come from the same project. A module reuses them and does not invent its own result, envelope or paging shape.

## Domain objects - CRUD, DTO and interfaces

While using CRUD operations, the send and received domain object are a DTO (Data Transfer Object) and not the actual domain object.
The domain object is only used in the internal layers (e.g. Application Layer, Domain Layer, Persistence Layer) and not exposed to the outside world.
The returned DTO is a XDto, where X is the name of the domain object; The sent DTO is either a XCreateDto for create operations or a XUpdateDto for update operations. Every CRUD operation MUST return the XDto of the resulting domain object, even if the operation is a delete operation. This allows the client to have the most up-to-date information about the domain object after the operation.

The DTOs and the domain object MUST have a shared interface, this allows for easy mapping between the two and ensures that added properties to the domain object are also available in the DTOs.

### Example

For example the shared interface in `Domain.Shared` layer would look like this:
Only shared properties are defined in the interface.

```csharp
/// <summary>Represents a user in the authentication system.</summary>
public interface IUser
{
    /// <summary>The unique username, human readable identifier.</summary>
    string UserName { get; set; }

    ...
}
```

The entity in the `Domain` layer would look like this:
The entity implements can have additional properties not exposed in the DTOs, most likely for internal use only or
auditing purposes.

```csharp
public sealed class User : IEntity<UserId>,
    IUser,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <inheritdoc />
    public UserId Id { get; set; }

    /// <inheritdoc />
    public string UserName { get; set; }

    /// <summary>The hashed password.</summary>
    public string Password { get; set; }

    ...
}
```

In the `Application.Contract` layer will be the DTOs and the service interfaces.
The main DTO which gets returned should contain the id and could also contain auditing properties.

```csharp
public sealed class UserDto : IUser, IEntity<UserId>
{
    /// <inheritdoc />
    public UserId Id { get; set; }

    /// <inheritdoc />
    public string UserName { get; set; }

    ...
}
```

The CreateDto and UpdateDto MUST NOT contain the id and auditing properties, as they are not changeable by the client.

```csharp
public sealed class UserCreateDto : IUser
{
    /// <inheritdoc />
    public string UserName { get; set; }

    ...
}

public sealed class UserUpdateDto : IUser
{
    /// <inheritdoc />
    public string UserName { get; set; }

    ...
}
```

It is better to make for each DTO, Create and Update, a separate class, even if they currently have the same
properties, as they might diverge in the future and it is better to have a clear separation between them.
For example when the username should not be changeable, it would be removed from the UpdateDto but remain in the
CreateDto. Interfaces for this scenario should also be defined, maybe like `IUserUpdate` and `IUser` would then inherit
it.
