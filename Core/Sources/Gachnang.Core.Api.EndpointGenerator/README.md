# Gachnang.Core.Api.EndpointGenerator

_Turns a Refit contract into minimal-API endpoints, their OpenAPI metadata and a register class._

A `netstandard2.0` Roslyn incremental generator (`IsRoslynComponent`, `EnforceExtendedAnalyzerRules`). It is referenced
as an analyzer, never as a runtime dependency:

```xml
<ProjectReference Include="..\..\..\..\Core\Sources\Gachnang.Core.Api.EndpointGenerator\Gachnang.Core.Api.EndpointGenerator.csproj"
                  OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

Both module `Api` projects (`Gachnang.Auth.Api`, `Gachnang.UrlShortener.Api`) do that. **No** production project
references the generator as a runtime assembly - `Gachnang.Core.Api` does not reference it at all, so the claim
that its `AddRefitEndpoints`/`MapRefitEndpoints` come "from the generator" holds only for the module APIs that apply it.
Only the generator test project adds `ReferenceOutputAssembly="true"`, because it drives the generator type directly.
This is what makes
the contract in `Application.Contract` the single definition of an API: the endpoints, their bindings and their
documentation are derived, not written twice. The rules a contract has to follow are in
[CONVENTION.md - Endpoints](../../../CONVENTION.md#endpoints-refit--endpointgenerator); this file documents the generator.

## Inputs

| From                                                        | What the generator reads                                                                                   |
| ----------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| A class marked `[EndpointForRefit<TInterface>]`               | The starting point: `TInterface` is the Refit contract, the marked class implements the generated interface.   |
| Refit attributes on `TInterface`                              | `Get`/`Post`/`Put`/`Delete`/`Patch`/`Options`/`Head`, `Body`, `Query`, `AliasAs`, `Header`, `Multipart`.        |
| Core metadata attributes (`Gachnang.Core.Api.Shared`)          | `MapApiAudience`, `ProducesResponse<T>`, `ProducesProblem`, `ProducesValidationProblem`, `WithTags`, `HasLocalization`. |
| ASP.NET binding attributes                                     | `FromRoute`, `FromQuery`, `FromBody`, `FromForm`, `FromHeader`, `AsParameters` - honoured when a contract already carries them. |
| XML documentation of the referenced contract assembly          | `API.props` at the repository root feeds every referenced project's generated XML file to the compilation as an `AdditionalFile`, so summaries and parameter docs reach the OpenAPI document. |

## Outputs

| Generated                                                              | Content                                                                                                                    |
| ---------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| `I{Contract}Endpoints` (`public interface`, one file per contract, e.g. `IExampleServiceEndpoints.g.cs`) | One `Task<IResult> MethodAsync(HttpContext httpContext, ...)` per contract method; the interface the decorated endpoint class implements. |
| `{Interface}EndpointsConfiguration` (`internal static`, e.g. `ExampleServiceEndpointsConfiguration`) with `public static IReadOnlyDictionary<string, IEndpointConventionBuilder> ConfigureEndpoints(IEndpointRouteBuilder)` - the interface name without its leading `I`, plus `Configuration` | The mapping: route template, HTTP method, audience/version metadata, produced status codes and content types, XML-derived descriptions. Keyed by method name, so a group's conventions are reachable per endpoint. |
| `RefitEndpointRegister.g.cs`                                             | `internal static IServiceCollection AddRefitEndpoints(this IServiceCollection)` (each endpoint class registered scoped against its generated interface) and `internal static IReadOnlyDictionary<string, IReadOnlyDictionary<string, IEndpointConventionBuilder>> MapRefitEndpoints(this IEndpointRouteBuilder)` keyed by endpoint class. |
| `RefitEndpointSchemaSource`                                              | `IXmlCommentSchemaSource` with the documented schemas, consumed by `XmlCommentSchemaRegistry` in [Gachnang.Core.Api](../Gachnang.Core.Api/README.md). Only emitted when there are schemas. |

A `[Query]` collection becomes `[FromQuery]` on the generated delegate, and a minimal api builds a repeated query key only
into an array: `List<string>`, `IList<string>` and `IReadOnlyList<string>` throw while the endpoint is built, so a contract
that sends a list in the query string declares `string[]`. [Core.Api - Parameter
binding](../Gachnang.Core.Api/README.md#parameter-binding) has the measurements.

A `CancellationToken` parameter of the contract never becomes an endpoint parameter - `BuildRefitParameters` drops it
(`Transformer.cs`), so the generated `I{Contract}Endpoints` method takes only `HttpContext` plus the bound inputs. The
cancellation token is then the **endpoint class's own job**: nothing in the generated code forwards it, so the implementation
has to pass `httpContext.RequestAborted` when it calls the service - as `ExampleServiceEndpoints.cs` does on every method.
That is the rule in [CONVENTION.md - Endpoints](../../../CONVENTION.md#endpoints-refit--endpointgenerator) and
`.opencodereview/rule.json` checks it; an endpoint class that forgets it silently loses request cancellation.

## Diagnostics

All four are in the category `EndpointGenerator` (not `Usage`) with `isEnabledByDefault: true`, and all but `GA007000`
report at the symbol's own location (`Location.None` for the crash).

| Id         | Severity | Message                                                                              | Cause                                                                    |
| ---------- | -------- | -------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------- |
| `GA007000` | Error    | `An error occurred while generating the controller for Refit interface: {message}`      | The generator threw; the operation is skipped for that interface.             |
| `GA007001` | Error    | `The controller need to be internal or public to be called.`                            | The endpoint class is `private`/`protected`, so DI cannot construct it.       |
| `GA007002` | Warning  | `The endpoint needs to implement {interface}.`                                          | `[EndpointForRefit<T>]` on a class that does not implement `I{T}Endpoints`.   |
| `GA007003` | Warning  | `The endpoint {Method} declares the produces status code {code} more than once; duplicates are ignored.` | Repeated `[ProducesResponse<T>(code)]` / `[ProducesProblem(code)]` for one status. |

## Working with generated code

`Common.props` sets `EmitCompilerGeneratedFiles=true`, so every emitted file is on disk under
`obj/Debug/net10.0/generated/Gachnang.Core.Api.EndpointGenerator/Gachnang.Core.Api.EndpointGeneration.EndpointGenerator/`
of the referencing project - the generator writes one `I{Contract}Endpoints.g.cs` per contract plus a shared
`RefitEndpointRegister.g.cs` (which also carries `RefitEndpointSchemaSource` when there are documented schemas). Read it there when a
route, a binding or a produced response is not what the contract appears to say - the generated body is the authoritative
answer to "what did I actually declare".

Generated files open with `#pragma warning disable` and close with `#pragma warning restore`: analyzer findings inside
them are silent on purpose. Review the contract and the endpoint class instead. Changing this generator only affects
consumers after a rebuild; a cached compiler server can hold the old analyzer, which
[CODE-STYLE.md](../../../CODE-STYLE.md#build-and-test) resolves with `dotnet build-server shutdown`.

Behaviour is covered by `Core/Tests/Gachnang.Core.Api.EndpointGenerator.Tests`: `ApiTests.cs` runs a real host through
`AddRefitEndpoints`/`MapRefitEndpoints` and asserts responses, `DiagnosticTests.cs` asserts the ids above,
`SourceGeneratorTests.cs` covers the generator output itself, `TransformerFeatureTests.cs`, `SchemaTests.cs`,
`OpenApiSchemaDocumentationTests.cs` and `XmlCommentAdditionalFileTests.cs` cover binding, schema and XML-comment output.
`TestData/Input/IExampleService.cs` with `ExampleServiceEndpoints.cs` is the canonical contract/endpoint pair to copy, and
`TestData/Expected/` holds the golden generated files (`IExampleServiceEndpoints.g.cs`, `RefitEndpointRegister.g.cs`)
compared by `SourceGeneratorTests.TestData_ProducesExpectedOutput` - **change them deliberately**, they are the
specification of what the generator emits. They are `Compile Remove`d and copied to the output instead, so they never take
part in compiling the test project. Refresh them with `UPDATE_EXPECTED=1` on the test run rather than by hand; the
comparison normalises line endings and collapses whitespace, so formatting-only churn does not fail it (and formatting
errors are not caught either). `GeneratorTestHelper.cs` runs the generator over `TestData/Input` for the other tests.

## Used by

`Gachnang.Auth.Api` and `Gachnang.UrlShortener.Api` as their endpoint source, and the generator tests.

## TODOs

- [ ] Diagnose a contract that forgets the cancellation token. A generated endpoint is expected to pass `httpContext.RequestAborted`, and a contract method without a `CancellationToken` is only caught in review.
  - Why: cancellation is the difference between a client disconnect releasing a request and one holding a database connection until the query finishes, and the reason the endpoints are generated at all is that no human has to remember that line - so the one thing a human can forget should be a diagnostic.
- [ ] Diagnose a contract outside the result pattern. The existing diagnostics cover the route and the produced types; a method returning anything other than `Task<Result<T, Problem>>` still generates.
  - Why: [CONVENTION.md](../../../CONVENTION.md) requires the result pattern on every service interface, and a generated endpoint for a raw return type hands the caller an exception instead of a problem, so the break appears in the calling module, far from the contract that caused it.
- [ ] Add the golden cases for the verbs no contract uses. `Options` and `Head` are supported by the generator and absent from the input contracts in the tests.
  - Why: an unsupported verb produces no route rather than an error, so the only thing that shows what the generator emits for those verbs is a golden file; today both verbs are shipped untested.
- [ ] Narrow the suppression in the generated header. `Constants.cs:25` opens every generated file with a bare `#pragma warning disable`.
  - Why: that silences every compiler and analyzer finding inside generated endpoints, including the ones the contract author could fix, so a real defect in the emitted code stays invisible for as long as the assembly compiles.
