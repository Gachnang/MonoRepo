# AGENTS.md

Instructions for AI agents working in this repository. Humans start in [README.md](README.md).

## Requirement keywords

The key words "MUST", "MUST NOT", "REQUIRED", "SHALL", "SHALL NOT", "SHOULD", "SHOULD NOT", "RECOMMENDED", "MAY", and
"OPTIONAL" in this document are to be interpreted as described below:

- **MUST**, **REQUIRED**, **SHALL**: the definition is an absolute requirement of the specification.
- **MUST NOT**, **SHALL NOT**: the definition is an absolute prohibition of the specification.
- **SHOULD**, **RECOMMENDED**: there may exist valid reasons in particular circumstances to ignore a particular item,
  but the full implications must be understood and carefully weighed before choosing a different course.
- **SHOULD NOT**, **NOT RECOMMENDED**: there may exist valid reasons in particular circumstances when the particular
  behavior is acceptable or even useful, but the full implications should be understood and the case carefully weighed
  before implementing any behavior described with this label.
- **MAY**, **OPTIONAL**: the item is truly optional.

These meanings apply to every document in this repository, including [CODE-STYLE.md](CODE-STYLE.md) and
[CONVENTION.md](CONVENTION.md).

## Common

- Brevity is good. This applies to code, comments and commit messages. Don't write a novel.
- Don't read or edit files outside of current solution-directory unless asked.

## Project structure

Mono-repository, modular solution. `Core/` is the own framework and holds no business logic, `Modules/` holds one folder
per domain, `Servers/` the backend applications, `Clients/` the frontend applications, `Orchestrations/` the Aspire
startup. The full overview, the folder map and the documentation index are in [README.md](README.md).

## Read before you act

| Task | Requirement |
| --- | --- |
| Write, change or refactor any code | MUST read [CODE-STYLE.md](CODE-STYLE.md) and [CONVENTION.md](CONVENTION.md) first |
| Review code, self-review your diff, or open a PR | MUST read [.opencodereview/rule.json](.opencodereview/rule.json) - the same conventions as per-file-pattern review rules |
| Work inside a project or module | MUST read its `README.md` |
| Only consume a project as a dependency | MAY read its `README.md` |

A `README.md` that contains nothing but `TODO` documents nothing yet - the rules you need are in
[CONVENTION.md](CONVENTION.md) and [CODE-STYLE.md](CODE-STYLE.md).

### Root documentation

- [README.md](README.md) - project overview, folder map, documentation index
- [CODE-STYLE.md](CODE-STYLE.md) - formatter and linter, build and test commands, XML documentation comment rules
- [CONVENTION.md](CONVENTION.md) - layers, Result-Pattern, Service versus Manager, Endpoints (Refit &
  EndpointGenerator), Unit of Work, query filters, domain objects and DTO rules
- [.opencodereview/rule.json](.opencodereview/rule.json) - mechanical review rules per file pattern

### Module and project documentation

| Project | What it answers |
| --- | --- |
| [Gachnang.Auth](Modules/Gachnang.Auth/README.md) | RBAC model, tables and relationships, open backlog of the auth module |
| [Gachnang.UrlShortener](Modules/Gachnang.UrlShortener/README.md) | TODO |
| [Gachnang.Core.Analyzers](Core/Sources/Gachnang.Core.Analyzers/README.md) | Why each analyzer rule (GA001001, GA001002, GA003001, GA004001) exists |
| [Gachnang.Core.Api](Core/Sources/Gachnang.Core.Api/README.md) | TODO |
| [Gachnang.Core.Api.EndpointGenerator](Core/Sources/Gachnang.Core.Api.EndpointGenerator/README.md) | TODO |
| [Gachnang.Core.Api.Shared](Core/Sources/Gachnang.Core.Api.Shared/README.md) | TODO |
| [Gachnang.Core.ApiClient](Core/Sources/Gachnang.Core.ApiClient/README.md) | TODO |
| [Gachnang.Core.Application](Core/Sources/Gachnang.Core.Application/README.md) | TODO |
| [Gachnang.Core.Application.Contract](Core/Sources/Gachnang.Core.Application.Contract/README.md) | TODO |
| [Gachnang.Core.Common](Core/Sources/Gachnang.Core.Common/README.md) | TODO |
| [Gachnang.Core.Domain](Core/Sources/Gachnang.Core.Domain/README.md) | TODO |
| [Gachnang.Core.Domain.Shared](Core/Sources/Gachnang.Core.Domain.Shared/README.md) | TODO |
| [Gachnang.Core.Persistence](Core/Sources/Gachnang.Core.Persistence/README.md) | TODO |
| [Gachnang.Core.Shedulers](Core/Sources/Gachnang.Core.Shedulers/README.md) | TODO |
| [Gachnang.Gateway.Server](Servers/Gachnang.Gateway.Server/README.md) | TODO |
| [Gachnang.UrlShortener.Server](Servers/Gachnang.UrlShortener.Server/README.md) | TODO |
| [Gachnang.Auth.Migrator.Runner](Servers/Gachnang.Auth.Migrator.Runner/README.md) | TODO |
| [Gachnang.Auth.Server (client)](Clients/Auth/Sources/Gachnang.Auth.Server/README.md) | TODO |
| [Orchestrations](Orchestrations/README.md) | TODO |

## Git workflow

- Branch from "main" and PRs target back to "main".
- Commit format: <convention, e.g. Conventional Commits>.
- Never commit, push, or open a PR unless asked.
