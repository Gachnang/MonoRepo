# Gachnang

_Mono-Repository for Gachnang_

This project is a mono-repository containing a modular solution. While the backend is a modular monolith with
infrastructure-services like gateways, the clients are treated as own services with different audience and use-cases.
It uses Aspire to orchestrate the different services and clients, so startup project is
`./Orchestrations/Gachnang.Aspire/Gachnang.Aspire.AppHost/Gachnang.Aspire.AppHost.csproj`.

TODO: describe what Gachnang does for its users, not how it is built.

## Documentation

| File | What it answers |
| --- | --- |
| [AGENTS.md](AGENTS.md) | How an AI agent is told to work here: requirement keywords, what to read before acting, git workflow |
| [CODE-STYLE.md](CODE-STYLE.md) | Which formatter and linter to run, how to build and test, how to write XML documentation comments |
| [CONVENTION.md](CONVENTION.md) | Which layer owns what: Result-Pattern, Service versus Manager, Endpoints (Refit & EndpointGenerator), Unit of Work, query filters, domain objects and DTOs |
| [.opencodereview/rule.json](.opencodereview/rule.json) | The same conventions expressed as review rules per file pattern |

### Modules and projects

| Area | Documentation |
| --- | --- |
| Modules | [Gachnang.Auth](Modules/Gachnang.Auth/README.md) - comprehensive identity and access management · [Gachnang.UrlShortener](Modules/Gachnang.UrlShortener/README.md) - URL shortener service |
| Core | [Analyzers](Core/Sources/Gachnang.Core.Analyzers/README.md) · [Api](Core/Sources/Gachnang.Core.Api/README.md) · [Api.EndpointGenerator](Core/Sources/Gachnang.Core.Api.EndpointGenerator/README.md) · [Api.Shared](Core/Sources/Gachnang.Core.Api.Shared/README.md) · [ApiClient](Core/Sources/Gachnang.Core.ApiClient/README.md) · [Application](Core/Sources/Gachnang.Core.Application/README.md) · [Application.Contract](Core/Sources/Gachnang.Core.Application.Contract/README.md) · [Common](Core/Sources/Gachnang.Core.Common/README.md) · [Domain](Core/Sources/Gachnang.Core.Domain/README.md) · [Domain.Shared](Core/Sources/Gachnang.Core.Domain.Shared/README.md) · [Persistence](Core/Sources/Gachnang.Core.Persistence/README.md) · [Shedulers](Core/Sources/Gachnang.Core.Shedulers/README.md) |
| Servers | [Gachnang.Gateway.Server](Servers/Gachnang.Gateway.Server/README.md) · [Gachnang.UrlShortener.Server](Servers/Gachnang.UrlShortener.Server/README.md) · [Gachnang.Auth.Migrator.Runner](Servers/Gachnang.Auth.Migrator.Runner/README.md) |
| Clients | [Gachnang.Auth.Server](Clients/Auth/Sources/Gachnang.Auth.Server/README.md) |
| Orchestrations | [Aspire AppHost and ServiceDefaults](Orchestrations/README.md) |

## Folders

- `Benchmarks/` - benchmarks used to verify the performance and code decisions programmatically
- `Clients/` - the clients running as the frontend. Each folder inside represent a own client with own audience and
  use-cases. The clients are running servers.
  - `Clients/{ClientName}/Sources/` - contains the source code for the client
  - `Clients/{ClientName}/Tests/` - contains the tests of the source code for the client
- `Core/` - core application code, contains the own framework on which the other modules based on. It will not contain
  any business logic
  - `Core/Sources/` - contains the source code for the core
  - `Core/Tests/` - contains the tests of the source code for the core
- `Modules/` - contains the modules, each folder inside represent separate domain
  - `Modules/{ModuleName}/Sources/` - contains the source code for the module
  - `Modules/{ModuleName}/Tests/` - contains the tests of the source code for the module
- `Orchestrations/` - Aspire project which orchestrates the whole project
- `Servers/` - the servers running as the backend. Each folder inside represent a own server-application running
  separately

## Getting started

TODO: prerequisites, start the stack with Aspire, build and test, where to add a first feature.
Build and test commands are documented in [CODE-STYLE.md](CODE-STYLE.md#build-and-test).
