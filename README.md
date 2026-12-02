# Gachnang

_Mono-Repository for Gachnang_

This project is a mono-repository containing a modular solution. While the backend is a modular monolith with infrastructure-services like gateways, the clients are treated as own services with different audience and use-cases.
It uses Aspire to orchestrate the different services and clients, so startup project is `./Orchestrations/Gachnang.Aspire.AppHost/Gachnang.Aspire.AppHost.csproj`.

## Documentation

| File | What it answers |
| --- | --- |
| [AGENTS.md](AGENTS.md) | How an AI agent is told to work here: requirement keywords, what to read before acting, git workflow |
| [CODE-STYLE.md](CODE-STYLE.md) | Which formatter and linter to run, how to build and test, how to write XML documentation comments |
| [CONVENTION.md](CONVENTION.md) | Which layer owns what: Result-Pattern, Service versus Manager, Endpoints (Refit & EndpointGenerator), Unit of Work, query filters, domain objects and DTOs |
| [.opencodereview/rule.json](.opencodereview/rule.json) | The same conventions expressed as review rules per file pattern |
| [DOC-STYLE.md](DOC-STYLE.md) | The documentation for the documentation: who owns which fact, how a `README.md` is structured, how docs stay current, the maintenance map of all READMEs |

## Folders

- `Benchmarks/` - benchmarks used to verify the performance and code decisions programmatically
- `Clients/` - the clients running as the frontend. Each folder inside represent a own client with own audience and use-cases. The clients are running servers.
  - `Clients/{ClientName}/Sources/` - contains the source code for the client
  - `Clients/{ClientName}/Tests/` - contains the tests of the source code for the client
- `Core/` - core application code, contains the own framework on which the other modules based on. It will not contain any business logic
  - `Core/Sources/` - contains the source code for the core
  - `Core/Tests/` - contains the tests of the source code for the core
- `Modules/` - contains the modules, each folder inside represent separate domain
  - `Modules/{ModuleName}/Sources/` - contains the source code for the module
  - `Modules/{ModuleName}/Tests/` - contains the tests of the source code for the module
- `Orchestrations/` - Aspire project which orchestrates the whole project
- `Servers/` - the servers running as the backend. Each folder inside represent a own server-application running separately

### Clients

| Name | Summary |
| --- | --- |
| [Gachnang.Auth.Server](Clients/Auth/Sources/Gachnang.Auth.Server/README.md) | Razor Pages UI and OpenIddict host of the Auth module: login, two-factor, tenant selection, consent and the connect endpoints |

### Core

| Name | Summary |
| --- | --- |
| [Analyzers](Core/Sources/Gachnang.Core.Analyzers/README.md) | Why each analyzer rule exists: GA001001, GA001002, GA003001, GA004001 |
| [Api](Core/Sources/Gachnang.Core.Api/README.md) | The HTTP layer every module API stands on: audiences, versions, OpenAPI documents, problem-to-response mapping |
| [Api.Shared](Core/Sources/Gachnang.Core.Api.Shared/README.md) | The contract vocabulary both sides compile against: audiences, route constants, metadata attributes |
| [Api.EndpointGenerator](Core/Sources/Gachnang.Core.Api.EndpointGenerator/README.md) | Source generator that turns a Refit contract into minimal-API endpoints, their OpenAPI metadata and a register class |
| [ApiClient](Core/Sources/Gachnang.Core.ApiClient/README.md) | The Refit plumbing that keeps `Result<T, Problem>` intact across a remote call |
| [Application](Core/Sources/Gachnang.Core.Application/README.md) | Application-layer infrastructure: the cache that obeys the unit of work |
| [Application.Contract](Core/Sources/Gachnang.Core.Application.Contract/README.md) | Shared vocabulary of every service contract: routes, validation, problems, their JSON shape |
| [Common](Core/Sources/Gachnang.Core.Common/README.md) | The implementations behind the `Domain.Shared` contracts: authentication state, context values and switches, primitives |
| [Domain](Core/Sources/Gachnang.Core.Domain/README.md) | Domain-side contracts without EF Core: repositories, unit of work, filter and trigger markers |
| [Domain.Shared](Core/Sources/Gachnang.Core.Domain.Shared/README.md) | The vocabulary every other project speaks: markers, `Result` and `Problem`, strongly typed ids, paging shapes |
| [Persistence](Core/Sources/Gachnang.Core.Persistence/README.md) | EF Core made to obey the domain: audit triggers, query filters, one unit of work over database and cache |
| [Shedulers](Core/Sources/Gachnang.Core.Shedulers/README.md) | Hangfire setup: one server per process, module queues, storage from configuration, how a job must be written |

### Modules

| Name | Summary |
| --- | --- |
| [Gachnang.Auth](Modules/Gachnang.Auth/README.md) | Comprehensive identity and access management |
| [Gachnang.UrlShortener](Modules/Gachnang.UrlShortener/README.md) | URL shortener service |

### Servers

| Name | Summary |
| --- | --- |
| [Gachnang.Gateway.Server](Servers/Gachnang.Gateway.Server/README.md) | YARP reverse proxy and OpenAPI aggregator in front of the module servers, routing per audience, routes read from the module documents |
| [Gachnang.UrlShortener.Server](Servers/Gachnang.UrlShortener.Server/README.md) | Host process for the UrlShortener module: what it registers, in which order, and its connection strings |
| [Gachnang.Auth.Migrator.Runner](Servers/Gachnang.Auth.Migrator.Runner/README.md) | Short-lived console host that runs the Auth schema and data migrations and exits: which ones, in what order, how they are tracked |

### Orchestrations

[Aspire](https://aspire.dev/) is an agent-ready, code-first tool for composing, debugging, and deploying distributed applications.
Use the `aspire docs` and `aspire docs api` command groups to browse, search, and retrieve Aspire documentation and API reference content without leaving the terminal.

Our documentation for [Aspire AppHost and ServiceDefaults](Orchestrations/README.md) and, for publishing the model to Docker, [Deployment](Orchestrations/Deployment.md).

## Getting started

Prerequisites: a .NET SDK satisfying `global.json` (`10.0.203`, `rollForward: latestMinor`), a running Docker engine - Redis and SQL Server are started as containers - and the Aspire CLI `17.0` (`dotnet tool install -g Aspire.Cli`), which supplies dashboard and developer control plane. No Aspire workload is needed.

```powershell
dotnet restore
dotnet run --project Orchestrations/Gachnang.Aspire.AppHost
```

The Aspire dashboard opens at `https://localhost:17186` and starts Redis, SQL Server, both gateways, the auth server, the auth migrator and the urlshortener server. The `auth-migrator-runner` applies the EF Core migrations of the Auth schema, fills the data the schema cannot express (service accounts, OpenIddict clients, the right catalogue) and exits; the auth server starts only after it succeeded. Every other service applies its own EF Core migrations on startup (`DbContextMigrationOption:MigrateOnStartup` defaults to `true`). Resource names, ports and the development parameter values are in [Orchestrations/README.md](Orchestrations/README.md).

Every service serves Swagger UI at `/swagger` and signs you in through the auth server, so the fastest way to see an
API work is the dashboard link of `urlshortener-server` -> `/swagger`. Without Aspire, the services keep their own
launch-profile ports: private gateway `8000`, public gateway `8005`, auth `8010`, urlshortener `8020`.

Build and test commands are documented in [CODE-STYLE.md](CODE-STYLE.md#build-and-test).

A first feature usually touches three places, in this order:

1. `Modules/<Module>/Sources/<Module>.Application.Contract.<Audience>/` - the `IXService` method with its Refit
   attributes, DTO and validator. This defines the route, see
   [CONVENTION.md - Endpoints](CONVENTION.md#endpoints-refit--endpointgenerator).
2. `Modules/<Module>/Sources/<Module>.Application/` - the `XService` implementation: access check, validation, unit of
   work, mapping. See [CONVENTION.md - Service versus Manager](CONVENTION.md#service-versus-manager-implementation).
3. `Modules/<Module>/Sources/<Module>.Api/` - the matching `XEndpoints` method, which resolves the service and turns the
   result into an `IResult`.

A new domain is a new folder under `Modules/` with the layers of
[CONVENTION.md - Layer structures](CONVENTION.md#layer-structures), registered in `Gachnang.slnx`, hosted by a server and
added to the AppHost; `Gachnang.UrlShortener` is the smallest complete example.

## TODOS

- [ ] Module "Communication" is missing
  Module to handle all communication, including Mail and Notifications. Overview of what was sent when to whom.
  - Deliver mail, everything private. `AuthEmailSender` in `Sources/Gachnang.Auth.Application/AuthUsers/AuthEmailSender.cs` is a placeholder that returns a "mail delivery is not implemented yet" problem.
  - Deliver Notification, client can request and read them (public) but sending them is only allowed by module itself (private)
- [ ] Module "Localisation" is missing
  Deliver localisation, `NullStringLocalizer` is the only `IStringLocalizer` implementation. Localisations are chared, some module may use the same localisation, so a own module handling them is the best approach.