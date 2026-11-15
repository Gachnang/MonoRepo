# Gachnang

_Mono-Repository for Gachnang_

This project is a mono-repository containing a modular solution. While the backend is a modular monolith with infrastructure-services like gateways, the clients are treated as own services with different audience and use-cases.
It uses Aspire to orchestrate the different services and clients, so startup project is `./Orchestrations/Gachnang.Aspire/Gachnang.Aspire.AppHost/Gachnang.Aspire.AppHost.csproj`.

## Documentation

| File | What it answers |
| --- | --- |
| [AGENTS.md](AGENTS.md) | How an AI agent is told to work here: requirement keywords, what to read before acting, git workflow |
| [CODE-STYLE.md](CODE-STYLE.md) | Which formatter and linter to run, how to build and test, how to write XML documentation comments |
| [CONVENTION.md](CONVENTION.md) | Which layer owns what: Result-Pattern, Service versus Manager, Endpoints (Refit & EndpointGenerator), Unit of Work, query filters, domain objects and DTOs |
| [.opencodereview/rule.json](.opencodereview/rule.json) | The same conventions expressed as review rules per file pattern |
| [DOC-TODO.md](DOC-TODO.md) | The documentation work list and maintenance map: what belongs in which README, which files to read to write or refresh it |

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
| --- | --- 
| [Gachnang.Auth.Server](Clients/Auth/Sources/Gachnang.Auth.Server/README.md) | TODO |


### Core

| Name | Summary |
| --- | --- |
| [Analyzers](Core/Sources/Gachnang.Core.Analyzers/README.md) | TODO |
| [Api](Core/Sources/Gachnang.Core.Api/README.md) | TODO |
| [Api.Shared](Core/Sources/Gachnang.Core.Api.Shared/README.md) | TODO |
| [Api.EndpointGenerator](Core/Sources/Gachnang.Core.Api.EndpointGenerator/README.md) | TODO |
| [ApiClient](Core/Sources/Gachnang.Core.ApiClient/README.md) | TODO |
| [Application](Core/Sources/Gachnang.Core.Application/README.md) | TODO |
| [Application.Contract](Core/Sources/Gachnang.Core.Application.Contract/README.md) | TODO |
| [Common](Core/Sources/Gachnang.Core.Common/README.md) | TODO |
| [Domain](Core/Sources/Gachnang.Core.Domain/README.md) | TODO |
| [Domain.Shared](Core/Sources/Gachnang.Core.Domain.Shared/README.md) | TODO |
| [Persistence](Core/Sources/Gachnang.Core.Persistence/README.md) | TODO |
| [Shedulers](Core/Sources/Gachnang.Core.Shedulers/README.md) | TODO |

### Modules

| Name | Summary |
| --- | --- |
| [Gachnang.Auth](Modules/Gachnang.Auth/README.md) | Comprehensive identity and access management |
| [Gachnang.UrlShortener](Modules/Gachnang.UrlShortener/README.md) | URL shortener service |

### Servers

| Name | Summary |
| --- | --- |
| [Gachnang.Gateway.Server](Servers/Gachnang.Gateway.Server/README.md) | Gateway server for handling incoming requests |
| [Gachnang.UrlShortener.Server](Servers/Gachnang.UrlShortener.Server/README.md) | URL shortener server |
| [Gachnang.Auth.Migrator.Runner](Servers/Gachnang.Auth.Migrator.Runner/README.md) | Authentication migrator runner |

### Orchestrations

[Aspire](https://aspire.dev/) is an agent-ready, code-first tool for composing, debugging, and deploying distributed applications.
Use the `aspire docs` and `aspire docs api` command groups to browse, search, and retrieve Aspire documentation and API reference content without leaving the terminal.

Our documentation for [Aspire AppHost and ServiceDefaults](Orchestrations/README.md).

## Getting started

Prerequisites: a .NET SDK satisfying `global.json` (`10.0.203`, `rollForward: latestMinor`) and a running Docker engine - Redis and SQL Server are started as containers.
Aspire 13 ships as an SDK package, no workload install is needed.

```powershell
dotnet restore
dotnet run --project Orchestrations/Gachnang.Aspire/Gachnang.Aspire.AppHost
```

The Aspire dashboard opens at `https://localhost:17186` and starts Redis, SQL Server, both gateways, the auth server,
the auth migrator and the urlshortener server. Each service applies its own EF Core migrations on startup
(`DbContextMigrationOption:MigrateOnStartup` defaults to `true`), the `auth-migrator-runner` then fills the data the
schema cannot express (service accounts, OpenIddict clients, the right catalogue). Resource names, ports and the
development parameter values are in [Orchestrations/README.md](Orchestrations/README.md).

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
