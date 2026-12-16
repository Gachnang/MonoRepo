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

| Task                                             | Requirement |
| ------------------------------------------------ | ----------- |
| Write, change or refactor any code               | MUST read [CODE-STYLE.md](CODE-STYLE.md) and [CONVENTION.md](CONVENTION.md) first |
| Fill or extend documentation                     | MUST read [DOC-STYLE.md](DOC-STYLE.md) for styling and structuring guidelines |
| Review code, self-review your diff, or open a PR | MUST read [.opencodereview/rule.json](.opencodereview/rule.json) (the same conventions as per-file-pattern review rules), [CODE-STYLE.md](CODE-STYLE.md) and [CONVENTION.md](CONVENTION.md) |
| Work inside a project or module                  | MUST read its `README.md` |
| Only consume a project as a dependency           | MAY read its `README.md` |
| Debug a service or run the application           | MUST read [Orchestrations/README.md](Orchestrations/README.md) |

### Root documentation

- [README.md](README.md) - project overview, folder map, documentation index
- [CODE-STYLE.md](CODE-STYLE.md) - formatter and linter, build and test commands, XML documentation comment rules
- [CONVENTION.md](CONVENTION.md) - layers, Result-Pattern, Service versus Manager, Endpoints (Refit & EndpointGenerator), Unit of Work, query filters, domain objects and DTO rules
- [.opencodereview/rule.json](.opencodereview/rule.json) - mechanical review rules per file pattern
- [DOC-STYLE.md](DOC-STYLE.md) - the documentation for the documentation: what belongs in which README, how to keep it current, the maintenance map of all READMEs and how to style, structure and format them

### Module and project documentation

| Project | What it answers |
| --- | --- |
| [Gachnang.Auth](Modules/Gachnang.Auth/README.md) | RBAC model, tables and relationships, open backlog of the auth module |
| [Gachnang.UrlShortener](Modules/Gachnang.UrlShortener/README.md) | Short-link model, tables and relationships, endpoints, paging and known limits |
| [Gachnang.Core.Analyzers](Core/Sources/Gachnang.Core.Analyzers/README.md) | Why each analyzer rule (GA001001, GA001002, GA003001, GA004001) exists |
| [Gachnang.Core.Api](Core/Sources/Gachnang.Core.Api/README.md) | What `AddGachnangCoreApi`/`UseGachnangCoreApi` set up: audiences, versions, OpenAPI documents, problem responses |
| [Gachnang.Core.Api.EndpointGenerator](Core/Sources/Gachnang.Core.Api.EndpointGenerator/README.md) | What the generator reads from a Refit contract, what it emits, GA007 diagnostics |
| [Gachnang.Core.Api.Shared](Core/Sources/Gachnang.Core.Api.Shared/README.md) | Audience enum, route constants and the metadata attributes both sides compile against |
| [Gachnang.Core.ApiClient](Core/Sources/Gachnang.Core.ApiClient/README.md) | How a Refit client is registered and how `Result<T, Problem>` survives the round trip |
| [Gachnang.Core.Application](Core/Sources/Gachnang.Core.Application/README.md) | The cache behind the unit of work: `ICache`, its transactional buffering, hybrid-cache settings |
| [Gachnang.Core.Application.Contract](Core/Sources/Gachnang.Core.Application.Contract/README.md) | Validation rule sets, Result/Problem extensions, the shared JSON serializer contexts |
| [Gachnang.Core.Common](Core/Sources/Gachnang.Core.Common/README.md) | The implementations behind the Domain.Shared contracts: authentication state, context values and switches, primitives |
| [Gachnang.Core.Domain](Core/Sources/Gachnang.Core.Domain/README.md) | Repository contracts, filter and trigger markers, the unit-of-work interface |
| [Gachnang.Core.Domain.Shared](Core/Sources/Gachnang.Core.Domain.Shared/README.md) | Marker interfaces, `Result` and `Problem`, strongly typed ids, paging shapes |
| [Gachnang.Core.Persistence](Core/Sources/Gachnang.Core.Persistence/README.md) | EF Core plumbing: audit triggers, query filters, what a commit really does, DbContext registrations |
| [Gachnang.Core.Shedulers](Core/Sources/Gachnang.Core.Shedulers/README.md) | Hangfire setup: one server per process, module queues, storage connection, how a job must be written |
| [Gachnang.Gateway.Server](Servers/Gachnang.Gateway.Server/README.md) | YARP routing per audience, how the routes come from the OpenAPI documents of the modules, OpenAPI and Swagger aggregation across upstreams |
| [Gachnang.UrlShortener.Server](Servers/Gachnang.UrlShortener.Server/README.md) | What a module host registers and in which order, connection strings, how to add another host |
| [Gachnang.Auth.Migrator.Runner](Servers/Gachnang.Auth.Migrator.Runner/README.md) | Which schema and data migrations run, in what order, under which service account, how they are tracked |
| [Gachnang.Auth.Server (client)](Clients/Auth/Sources/Gachnang.Auth.Server/README.md) | The login, two-factor, tenant-selection and consent pages and the OpenIddict endpoints they serve |
| [Orchestrations](Orchestrations/README.md) | Aspire resources, ports and parameters, ServiceDefaults, how to start and how to add a service |

### Keep the documentation current

The rules above make you read the documentation of what you are about to change, so you already have the context to
update it. Documentation that lags behind the code is a defect: the next agent reads it and copies the lie.

- Changed a project: MUST update that project's `README.md` in the same change when the change touches what the README describes: purpose, public types, registration methods, routes, ports, configuration keys, tables, known limits.
- Changed a rule: MUST update [CONVENTION.md](CONVENTION.md), [CODE-STYLE.md](CODE-STYLE.md) or [DOC-STYLE.md](DOC-STYLE.md); a code rule MUST also update the matching entry in [.opencodereview/rule.json](.opencodereview/rule.json), they are the same rules in two shapes.
- Added, removed or renamed a project: MUST update the index in [README.md](README.md) and the table above.
- Started a new project: MUST add its `README.md` with at least what it is for and how it is used, add its row to the maintenance map in [DOC-STYLE.md](DOC-STYLE.md), and remove it from the "Not documented on purpose" list there if it appears.
- Behavior changed, README untouched: MUST name the reason in the commit message or PR description.
- Details in implementation that the consumer does not need to know: MUST NOT be copied into the README, keep it in the code. Only write what the consumer of that project must know, keep it general, for more detail the consumer can still read the code. 

## Git workflow

- Branch from "main" and PRs target back to "main".
- Commit format: Keep it a single line per commit if possible, for a squashed commit or PR, the message can be a few lines, but more is a smell that the PR is too big.
  - <ModuleName>: <short description> (e.g. "Auth: Add new endpoint for user login")
  - <ModuleName1>, <ModuleName2>: <short description> (e.g. "Auth, UrlShortener: Update API contracts")
  - All: <short description> (e.g. "All: Update dependencies")
- Never commit, push, or open a PR unless asked. You MAY give feedback how you would name this commit or PR, but do not do it yourself. The human will decide the final commit message and PR title.

## Code style

- Formatter: `jb cleanupcode`, Linter: `jb inspectcode`. Run them; do not hand-format.
  - If the Formatter or Linter tool is not found, inform user to read "https://www.jetbrains.com/help/resharper/ReSharper_Command_Line_Tools.html#install-and-use-resharper-command-line-tools-as-net-core-tools" and install the required ReSharper Command Line Tools with `dotnet tool install -g JetBrains.ReSharper.GlobalTools`.
  - `jb inspectcode|cleanupcode --help` for help
  - To find code issues in a solution, run `jb inspectcode Gachnang.slnx -o=<PathToOutputFile>`
  - To find code issues in a project, run `jb inspectcode <PathToProjectFile> -o=<PathToOutputFile>`
  - To reformat code and fix code style in a solution, run `jb cleanupcode Gachnang.slnx`
  - To reformat code and fix code style in specific files, run `jb cleanupcode <PathToFile1> <PathToFile2> <PathToFile3>`
  - Make sure to call them from solution-root-path so it finds `.editorconfig`
  - After you finish editing files, run `jb cleanupcode` on the changed files - not after every edit and not only before commit. Never run it on files you are not changing.
- Zero warnings is the goal: a change MUST NOT introduce new build warnings or new `jb inspectcode` findings - build and inspect the changed projects before committing, and fix or suppress with a stated justification anything the change introduced.
- Follow the patterns already in neighboring files.
- Do not add comments that restate the code.
- Do not reformat code you are not otherwise changing.
