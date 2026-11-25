# Gachnang.Core.Application.Contract

_The shared vocabulary of every service contract: routes, validation, problems and their JSON shape._

A module's `Application.Contract` project references this project (often through `Core.Api.Shared`) and every client
generated from those contracts runs against the same shapes. What lives here is what **every** contract needs but no
single domain owns: the route string type, the rule-set convention, the `ValidationResult` to `Problem` bridge, and the
source-generated JSON metadata for problems and ids. It references `Gachnang.Core.Api.Shared` and
`Gachnang.Core.Domain.Shared` and nothing else, so it stays cheap to depend on.

## What belongs here

| Area                                     | Types                                                              | Used for                                                            |
| ---------------------------------------- | ------------------------------------------------------------------ | ------------------------------------------------------------------- |
| Routes                                   | `Api.RouteString`                                                  | A route template as a type, not a loose string.                       |
| Validation                               | `ValidationRuleSets`, `ValidatorExtensions`, `ValidationResultExtensions` | Server/client rule sets and the `Problem` conversion.          |
| Result consumption                       | `ResultExtensions` (`IfFaulted`, `Match`)                          | Reading a `Result<T, Problem>` without branching on `IsSuccess`.      |
| Serialization                            | `CoreJsonSerializerContext` (internal), `CoreGenericJsonSerializerContext` (internal), `ServiceCollectionExtension.ConfigureJsonSerializerOptions` | Source-generated JSON for problems, paging and ids. |
| Registration                             | `ServiceRegistrationCoreApplicationContract.AddGachnangCoreApplicationContract()` | Wires the resolver chain and the id converters.            |

Domain service interfaces (`IUserService`), DTOs and problems of a domain do **not** live here - they belong to the
module's own contract projects. See [CONVENTION.md - Layer structures](../../../CONVENTION.md#layer-structures).

## Routes

`RouteString` is a `readonly struct` of `BasePath`, `Pattern` and `IsPublic`, constructed with
`[StringSyntax("Route")]` strings and convertible to `string` (implicit operator). `ToString()` joins base path and
pattern with exactly one `/`, so a module declares its routes once as data - `ShortUrlRoutes.Redirect = new("",
"/s/{shortenedUrl}")` is the root-level redirect, `new(BasePath, "{shortUrlId:long}")` the id route - and both the
contract and the endpoint generator read the same value instead of a magic string. `RouteTemplateExtensions.Format(
routeString, values)` fills the `{parameter}` slots in order.

## Validation

FluentValidation rule sets split the same validator between the two places it runs:

- `ValidationRuleSets.Server` - rules only the server can evaluate (uniqueness against the database, state that needs a
  repository).
- Rules without a rule set - the shape rules both sides can check.

`ValidationRuleSets.ValidationStrategyIncludingRuleSetServer(options)` is the `ValidationStrategy<T>` to pass when
validating on the server: it adds the `Server` rule set **and** calls `IncludeRulesNotInRuleSet()`, because without that
call every rule defined outside a rule set would be silently dropped.

`ValidatorExtensions.ValidateAsync(validator, instance, options, contextData, cancellationToken)` builds the
`ValidationContext`, puts `contextData` into `RootContextData` (how a validator reaches the current user or tenant
without a service locator) and runs the validation.

The house pattern on top of it: each module validator declares its own `ValidateServerAsync(instance, entryPoint,
cancellationToken)` that forwards to `this.ValidateAsync(instance,
ValidationRuleSets.ValidationStrategyIncludingRuleSetServer, cancellationToken)` - that is the method the service
implementations call, as in
[CONVENTION.md - Service versus Manager](../../../CONVENTION.md#service-versus-manager-implementation).

`ValidationResultExtensions.ToValidationProblem(validationResult, title = "Validation failed")` turns a
`ValidationResult` into the core `ValidationProblem` - `Detail` is the rendered message list, `Errors` the dictionary of
member names to messages. That single conversion is what lets a controller answer `400` with a body the clients
understand, so a service never returns a `ValidationResult` across its boundary.

## Consuming a result

`ResultExtensions` gives the functional shortcuts on top of `Result<TValue, TProblem>`:

- `IfFaulted(value)`, `IfFaulted(problem => value)`, `IfFaulted((problem, arg) => value)` - a fallback instead of an
  `if`.
- `Match(onValue, onProblem)` and the two `TArg` overloads - collapse both branches into one expression, e.g. when
  mapping a result to a DTO or a problem.

These are convenience only: a service that needs the problem itself should keep using `IsSuccess`/`Value`/`Problem` as
in the convention examples.

## Serialization

`CoreJsonSerializerContext` is a source-generated `JsonSerializerContext` (`WriteIndented`) covering `Problem`,
`ForbiddenProblem`, `ConcurrencyProblem`, `NotFoundProblem`, `ValidationProblem`, `UnauthorizedProblem` and
`PagedRequest`. `CoreGenericJsonSerializerContext` is the companion `IJsonTypeInfoResolver` for the open generic shapes
(`Result<TValue, TProblem>`, `PagedResult<TData>`) that a closed `[JsonSerializable]` list cannot express.

Both are **`internal`** and this project grants no `InternalsVisibleTo`, so a module never references them directly - they
are wired by `AddGachnangCoreApplicationContract()` into the resolver chain. A module that needs its own types serialized
registers its **own** public context (e.g. `UrlShortenerJsonSerializerContextPublic.Default`) through
`ConfigureJsonSerializerOptions`, which appends to that chain.

`ConfigureJsonSerializerOptions(jsonTypeInfoResolvers?, jsonConverters?)` reuses an already registered
`JsonSerializerOptions` - keyed or not - and otherwise creates one from `JsonSerializerOptions.Web`, then appends the
resolvers to `TypeInfoResolverChain` and the converters to the chain. Registrations are additive, which is why a module
can call the same extension with its own context.

`AddGachnangCoreApplicationContract()` registers the two core resolvers plus the `System.Text.Json` converters of the
core strongly typed ids (`UserId`, `TenantId`, `HistoryId`).

Two things to remember when extending contracts:

1. A new problem type or paged shape that has to serialize without reflection needs a `[JsonSerializable]` entry here
   (or in the module's own context) - source generation does not discover types on its own.
2. A new strongly typed id crossing an API boundary needs its converter registered, otherwise it does not arrive as the
   string the clients expect.

## Used by

`Gachnang.Core.Api`, `Gachnang.Core.ApiClient`, `Gachnang.Core.Application` and every module's
`Application.Contract.Public` / `Application.Contract.Private`, which is what puts it on both the server and the
generated client.

## TODOs

- [ ] Test the validation helpers. `ValidationRuleSets`, `ValidatorExtensions.ValidateAsync` and `ValidationResultExtensions.ToValidationProblem` have no tests.
  - Why: this project documents that a rule used with the wrong strategy is dropped in silence and that the errors dictionary is the response body a client parses; a rule that stops firing changes what a caller may send without changing a single line of the contract.
- [ ] Test the JSON options wiring. `ConfigureJsonSerializerOptions` - keyed and non-keyed resolution, additive registration, converters - is uncovered.
  - Why: the options instance is a singleton that has to be complete before the first request leaves the process, so a registration that runs too late shows up as broken serialisation in a host, far from here, where nobody thinks to look.
- [ ] Check every problem type against the resolver. Each `Problem` subclass has to appear in a `[JsonSerializable]` list, and nothing enforces that it does.
  - Why: a problem type that is missing from the list arrives on the client as the wrong type or as an empty problem - see [Gachnang.Core.ApiClient](../Gachnang.Core.ApiClient/README.md) - so only a test that walks the subclasses can catch it, and a module adds problem types without ever touching this project.
- [ ] Test `ResultExtensions`. `RouteTemplateExtensions.Format` is tested, `IfFaulted`/`Match` are not.
  - Why: The result helpers are in every service's happy path; a wrong join produces a route that answers 404 and reads like a missing endpoint.
- [ ] Remove `RouteString` and replace its usages with normal strings (Also get rid of consts holding the path, that was for a manual client, but refit replaces them also), the pattern is not used anymore, Refit needs string.