# Gachnang.Core.Api.Shared

_The contract vocabulary both sides compile against: audiences, route constants and the metadata attributes._

A `netstandard2.0` leaf with **no project references at all**. That is the whole point: a contract assembly can carry
route templates, audience markers and response metadata without dragging ASP.NET Core - or any server dependency - into
the generated client. `Gachnang.Core.Api` (server) and `Gachnang.Core.ApiClient` (client) both reference this project,
and so do the module contracts, which is why the attributes below are pure data with no behaviour.

## Contents

| Type                                                | Shape                                                        | Purpose                                                            |
| --------------------------------------------------- | ------------------------------------------------------------ | ------------------------------------------------------------------ |
| `ApiAudience`                                         | `enum : byte { Public = 1, Private = 2 }`                      | Which half of the system may call an endpoint.                       |
| `Extensions.ApiAudienceExtensions`                    | `ToStringFast`, `TryParseFast`                                 | Allocation-light name parsing for routing and document names.        |
| `ApiConsts`                                           | constants + `ApiVersionRegex`                                  | The route layout, in one place.                                      |
| `[EndpointForRefit<TInterface>]`                      | class, `AllowMultiple`                                         | Marks the server endpoint class that implements the generated `TInterface` contract. |
| `[MapApiAudience(audiences)]`                         | method, `params ApiAudience[]`, `AllowMultiple`                 | Exposes the operation on those audiences; anything else answers `404`. |
| `[ProducesResponse<T>(statusCode = 200, contentType, additionalContentTypes)]` | method, `AllowMultiple` | The success response type and code, for OpenAPI.            |
| `[ProducesProblem(statusCode = 500, contentType)]`    | method, `AllowMultiple`                                        | A documented error status without a body model.                        |
| `[ProducesValidationProblem(statusCode = 400, contentType)]` | method, `AllowMultiple`                                 | The `400` validation problem shape.                                    |
| `[WithTags(params tags)]`                             | method or interface, not `AllowMultiple`                      | OpenAPI grouping.                                                    |
| `[HasLocalization]`                                   | method                                                       | Adds the language query parameter to the document (`RequestLocalizationTransformer`). |
| `StatusCodes`                                         | constants                                                      | The status codes used by contracts, without an ASP.NET reference.    |

Only `[ProducesResponse<T>]` takes `additionalContentTypes` (`params string[]`); the two problem attributes take just
`statusCode` and `contentType`. `[EndpointForRefit<TInterface>]` targets classes, `[WithTags]` methods or interfaces, all
others methods; none of them is inherited (`Inherited = false`).

## Route constants

`ApiConsts` is the single definition of how a route starts:

```csharp
ApiBaseRoutePrefix     = "api"
ApiAudienceConstraint  = "apiAudience"
ApiAudienceParameter   = "{apiAudience:apiAudience}"
ApiBaseRoute           = "/api/{apiAudience:apiAudience}"
ApiVersionPrefix       = "v";  ApiVersion1 = "v1"
```

A contract names the group of its own resources on that base and gets the audience segment for free:

```csharp
const string GroupName = ApiConsts.ApiBaseRoute + "/url-shortener/short-urls";

[Get($"{GroupName}/by-shortened-url/{shortenedUrl}")]
```

The segment behind the audience is the module name (`auth`, `url-shortener`) - it is what the gateway routes on, so a
route that skips it is unreachable through the gateway. A version is not part of the base route and never added
automatically: a route without a version segment is version 1, and a module that versions a group writes the literal
itself (`.../v2/...`). There is no optional version segment to declare - ASP.NET cannot skip an optional parameter with
segments behind it, `[Get("{base}/{apiVersion:apiVersion?}/short-urls")]` answers `/v2/short-urls` and `404`s the
versionless path it was meant to keep open.

Extracting the version out of an existing template is what `ApiVersionRegex` is for - it understands `v1`, `v1.2` and `v1.2-preview` through its `version`, `apiVersion`, `major`, `minor` and `status` groups, is case-insensitive, and has a 10 second `MatchTimeout`. `version` captures the whole segment **with** the `v` prefix, `apiVersion` captures the version **without** it (`v1.2-preview` yields `1.2-preview`). It anchors on a path segment (`(?:^|\/)v1(?:$|\/)`) in both directions, so a template must end with the version segment or continue with `/` - `/api/private/auth/v2/short-urls` matches, a version glued to another word (`/apiv1`) does not.

## Why these attributes and not the ASP.NET ones

`[ProducesResponseType]`, `[Tags]` and the minimal-API metadata live in ASP.NET Core. A Refit interface is compiled into
clients that must not reference ASP.NET, so the equivalents here are inert - the endpoint generator reads them and re-emits
the real ASP.NET metadata on the generated endpoint, and the OpenAPI layer reads the same source. Consequences worth
knowing:

- The attributes carry no logic; adding behaviour to them means adding it to the generator, not here.
- Because they are inert in a client, a contract that omits `[ProducesResponse<T>]` produces a `200`-less operation and
  a client whose success type has to be inferred from the return type alone.
- Refit 16's analyzer reports `RF015` for the constrained `{apiAudience:apiAudience}` token, since no method parameter
  matches it. It is suppressed in `Common.props` on purpose: `ApiAudienceHandler` in
  [Gachnang.Core.ApiClient](../Gachnang.Core.ApiClient/README.md) rewrites the token on the way out and
  `RefitSettings.AllowUnmatchedRouteParameters` accepts it at runtime.

## Used by

Referenced **directly** by `Gachnang.Core.Application.Contract`, `Gachnang.Core.ApiClient`,
`Gachnang.Core.Api.EndpointGenerator`, `Gachnang.UrlShortener.Application.Contract.Public` and
`Gachnang.UrlShortener.Application.Contract.Private`.

`Gachnang.Core.Api` and the Auth projects see it only **transitively**, through `Application.Contract` - none of them
declares the reference itself. That works today, but `Core.Api` is the main user of `ApiAudience`, `ApiConsts` and the
attributes, so a direct reference there is safer than relying on the transitive path.

## TODOs

- [ ] Add a test project. The assembly is pure logic - the audience conversions and the api version regex - and no project in `Core/Tests` references it.
  - Why: the fast conversions have to stay in step with the enum and the regex decides which routes count as a versioned document; both are string contracts where a typo matches nothing and fails quietly, and both are cheap to pin with a table of cases.
- [ ] Declare the dependency `Gachnang.Core.Api` actually has. It uses `ApiAudience`, `ApiConsts` and the attributes through a transitive reference.
  - Why: one dependency cleanup in `Application.Contract` breaks the build of the api core, and the fix is a single `ProjectReference` that says what the code uses.
