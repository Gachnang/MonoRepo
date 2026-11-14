# CONVENTION.md

How the code of this repository is organized: which layer owns which responsibility and how the pieces talk to each
other. How code and comments are formatted is in [CODE-STYLE.md](CODE-STYLE.md).

The same rules exist as machine-readable review rules, per file pattern, in
[.opencodereview/rule.json](.opencodereview/rule.json). Change one, change the other.

## Layer structures

The core and each module has multiple layers.

TODO: This section is current work in progress, ignore it for now.

## Result-Pattern with Problem

The result-pattern is a way to handle problems and exceptions in a consistent way and allows to differentiate between
expected problems (400: Validation, not found, etc) and unexpected errors (500: Internal Server Error).
We do not want to throw exceptions for expected problems, as they are not really exceptional and can be handled in a
more elegant way. Instead we want to return a Result object that contains the information about the problem and the data
if the operation was successful.

At least the exposed service interfaces inside `Application.Contracts` MUST return a `Result<T, Problem>` object, where
`T` is the type of the data that is returned if the operation was successful.
In the `API` layer, the controllers MUST return a `ProblemDetails` class when the operation was not successful, this
allows for a consistent error handling and allows the client to easily understand what went wrong.

Flows that intentionally run without authorization (token based password reset, e-mail confirmation) MUST answer an
unknown subject with the same problem as a known one. A status difference such as 404 versus 200 turns the endpoint into
an enumeration oracle over user ids and lets a caller probe account state.

## Service versus Manager implementation

### Service

The `IXService` interfaces in the `Application.Contracts` layer MUST be implemented in the `Application` layer, the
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

For example, the `IUserService` interface in the `Application.Contracts` layer would look like this:

```c#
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

```c#
internal sealed class UserService : IUserService
{
    private readonly IAuthenticationState _authenticationState;
    private readonly UserCreateDtoValidator _userCreateDtoValidator;
    private readonly IUserManager _userManager;
    private readonly IUserUnitOfWork _unitOfWork;

    public UserService(
        IAuthenticationState authenticationState,
        UserCreateDtoValidator userCreateDtoValidator,
        IUserManager userManager,
        IUserUnitOfWork unitOfWork)
    {
        _authenticationState = authenticationState;
        _userCreateDtoValidator = userCreateDtoValidator;
        _userManager = userManager;
        _unitOfWork = userUnitOfWork;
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

```c#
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

<!-- TODO: candidate to move the "how it is wired" detail to Core/Sources/Gachnang.Core.Api/README.md -->

Endpoints are defined once as a Refit-style service interface and reused on both sides:

- **Client**: the same interface is registered as typed REST client with `AddGachnangCoreRefitClient<IXxxService>(...)`
  in the module's `ApiClient` project; Refit generates the HTTP client implementation.
- **Server**: the incremental source generator `Gachnang.Core.Api.EndpointGenerator` reads the interface and generates
  ASP.NET Core minimal API endpoints (route mapping, model binding, OpenAPI metadata) plus the DI registration.

Reference example: `Core/Tests/Gachnang.Core.Api.EndpointGenerator.Tests/TestData/Input/IExampleService.cs` and its
endpoint implementation `ExampleServiceEndpoints.cs`.

### Service interface (the contract)

The `IXService` interface lives in the module's `Application.Contracts` layer. Follow the Result-Pattern: exposed
methods MUST return `Result<T, Problem>`.

- Route: Refit HTTP method attributes (`[Get]`, `[Post]`, `[Put]`, `[Patch]`, `[Delete]`) whose template always starts
  with `ApiConsts.ApiBaseRouteV1` (= `/api/{apiAudience:apiAudience}/v1`; `V2` exists as well).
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
- The `CancellationToken cancellationToken = default` parameter is dropped from the generated endpoint; the generated
  code passes `httpContext.RequestAborted`.
- XML doc comments on interface methods/parameters flow into the OpenAPI documentation (`HasXmlComment`), see
  [CODE-STYLE.md](CODE-STYLE.md#xml-documentation-comments).

### Endpoint implementation (the server side)

In the module's `{Module}.Api` project create a sealed class decorated with `[EndpointForRefit<IXxxService>]`. The
generator produces `IXxxServiceEndpoints`; the class implements it:

```c#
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

<!-- TODO: candidate to move "how the UoW commits and what happens behind the scenes" to Core/Sources/Gachnang.Core.Persistence/README.md -->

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

```c#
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

TODO: This section is current work in progress, ignore it for now.

## Domain objects - Interfaces from Core.Domain.Shared

TODO: This section is current work in progress, ignore it for now.

## Domain objects - CRUD, DTO and interfaces

While using CRUD operations, the send and received domain object are a DTO (Data Transfer Object) and not the actual
domain object. The domain object is only used in the internal layers (e.g. Application Layer, Domain Layer, Persistence
Layer) and not exposed to the outside world.
The returned DTO is a XDto, where X is the name of the domain object; The sent DTO is either a XCreateDto for create
operations or a XUpdateDto for update operations. Every CRUD operation MUST return the XDto of the resulting domain
object, even if the operation is a delete operation. This allows the client to have the most up-to-date information
about the domain object after the operation.

The DTOs and the domain object MUST have the same interface, this allows for easy mapping between the two and ensures
that added properties to the domain object are also available in the DTOs.

### Example

For example the shared interface in `Domain.Shared` layer would look like this:
Only shared properties are defined in the interface.

```c#
/// <summary>Represents a user in the authentication system.</summary>
interface IUser
{
    /// <summary>The unique username, human readable identifier.</summary>
    string UserName { get; set; }

    ...
}
```

The entity in the `Domain` layer would look like this:
The entity implements can have additional properties not exposed in the DTOs, most likely for internal use only or
auditing purposes.

```c#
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

In the `Application.Contracts` layer will be the DTOs and the service interfaces.
The main DTO which gets returned should contain the id and could also contain auditing properties.

```c#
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

```c#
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
