# Gachnang.Auth.Migrator.Runner

_Runs the Auth schema and data migrations as a short-lived console host_

## Introduction

The runner is a `IHost` without a web server. It starts, applies the Auth **schema** (EF migrations through
`DbContextMigrator` in [Gachnang.Core.Persistence](../../Core/Sources/Gachnang.Core.Persistence/README.md), which its
persistence registration also installs), then the Auth **data** migrations (rights, roles, OAuth clients, service
accounts), and exits - with code `1` when a migration failed. `auth-server` waits for that exit, so the servers of the
stack never answer against an unmigrated database. Every other module host still applies its own EF migrations on
startup via `DbContextMigrationOption:MigrateOnStartup`; the runner's own run makes that a no-op for Auth.

```csharp
HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddGachnangAuthMigrator();

IHost app = builder.Build();
app.Run();
```

`AddGachnangAuthMigrator()` (in
[Modules/Gachnang.Auth/Sources/Gachnang.Auth.Migrator](../../Modules/Gachnang.Auth/Sources/Gachnang.Auth.Migrator))
is `AddGachnangAuthApplication(withSheduler: false)`, binds the `AuthMigratorOptions` section, registers
`IAuthMigratorRunner` scoped and `AuthMigratorRunnerHostedService` as the hosted service that triggers the run.

## Order of steps

`AuthMigratorRunner.MigrateAsync` collects every non-abstract `IAuthMigration` in its own assembly, orders them by the
name in `[AuthMigration("<name>", alwaysRun)]` (ordinal-ignore-case, the `yyyyMMdd_` prefix is what sorts them),
reads the already applied rows from `unitOfWork.AuthMigrations` (newest row per name) and then, per migration:

1. open a fresh `AsyncServiceScope`,
2. authenticate the scope as the migrator service account - except for `20250603_AuthServiceAccount`, which is the
   migration that creates that account,
3. begin a unit of work, instantiate the migration with `ActivatorUtilities`, run `MigrateAsync`,
4. insert the `AuthMigration` row when the name was not applied before,
5. commit.

Before this loop the host has already awaited `DbContextMigrator<AuthDbContext>`: it registers as an `IHostedService`
under `AddGachnangDbContextPool`, ahead of the data-migration hosted service. In the runner
`DbContextMigrationOption:RetryMigration` is `false`, so a schema failure logs and gives up instead of retrying in the
process forever. `DbContextMigrator` swallows its failure, so the runner re-checks the schema before the loop: pending
EF migrations fail the run and the process exits `1` - the container restart policy is what retries the whole job.

A class without `[AuthMigration]` is skipped with a warning; a throwing migration is logged as
`Migration '{AuthMigrationName}' failed` and the loop stops; the process then exits with code `1`.

| Migration                      | Always run | Purpose                                                |
| ------------------------------ | ---------- | ------------------------------------------------------ |
| `20250603_AuthServiceAccount`  | yes        | creates/updates the service account used to run migrations and the accounts in `AuthMigratorOptions:ServiceAccounts` |
| `20250722_AuthClient`          | yes        | registers the OpenIddict clients from `AuthMigratorOptions:Clients` (the Swagger UI client and its redirect uris) |
| `20250820_AuthRights`          | yes        | writes the right catalogue of the module                |
| `20250829_AuthRightMappings`   | yes        | recomputes the resolved `AuthRoleRightMapping` table    |
| `20261202_UrlShortenerRights`  | yes        | seeds the UrlShortener short-url rights and the `UrlShortenerPrivateRead`/`UrlShortenerPrivateWrite` roles; grants them to no principal - assignment happens through the administration, see [UrlShortener README](../../Modules/Gachnang.UrlShortener/README.md) |

Every migration in the assembly is marked `alwaysRun: true`, so all five are applied again on each start and the
"already applied, skipping" branch only logs. Their writes are therefore expected to be idempotent upserts.

## Configuration

| Key                                                  | Default | Notes                                                       |
| ---------------------------------------------------- | ------- | ----------------------------------------------------------- |
| `AuthMigratorOptions:ServiceAccountAuthMigratorName` | empty   | the account every migration runs as; must exist after the first run |
| `AuthMigratorOptions:CloseApplicationAfterCompletion` | `true`  | `false` keeps the host alive after the run                  |
| `AuthMigratorOptions:ServiceAccounts__0__*`          | none    | `ServiceAccountName`, `ServiceAccountEmail`, `ServiceAccountPassword`, `ServiceAccountRoles` (roles are not applied by the service-account migration yet) |
| `AuthMigratorOptions:Clients__0__*`                  | none    | `DisplayName`, `ClientId`, `ClientSecret`, `RedirectUris` and `Permissions` as JSON strings |
| `ConnectionStrings:AuthDbContext`                    | none    | required, like any Auth host                                |
| `DbContextMigrationOption:RetryMigration`            | `true`  | the runner's `appsettings.json` sets `false`; the retry is the container restart policy, see [Order of steps](#order-of-steps) |

The AppHost fills the account and client values from its parameters (`ServiceAccountAuthMigratorEmail`,
`ServiceAccountAuthMigratorPassword`, `SwaggerOAuthClientId`, `SwaggerOAuthClientSecret`) and passes every registered
Swagger redirect uri as the `RedirectUris` JSON array.

## Running it

```powershell
dotnet run --project Servers/Gachnang.Auth.Migrator.Runner
```

needs a reachable SQL Server - the runner applies the Auth schema itself - plus the environment variables above. In the
AppHost it is the resource `auth-migrator-runner`, started after `AuthDbContext`, and `auth-server` waits for its
completion. This resource currently does not work in Visual Studio 2026
([developercommunity 10979648](https://developercommunity.visualstudio.com/t/10979648)); see the caveat below.

### Caveats

- A failed run exits with code `1` and a clean run with `0`; pipelines, restart policies and the waiting auth server
  can key off it.
- Because `auth-server` waits for the runner (`WaitForCompletion` in the AppHost, `service_completed_successfully` in
  compose), a runner that never starts or never succeeds keeps the auth server down - the gateways and the urlshortener
  server still start, but nothing can sign in. In Visual Studio 2026 the runner resource does not start
  ([developercommunity 10979648](https://developercommunity.visualstudio.com/t/10979648)), so there the login flows are
  down as well - run the AppHost with `dotnet run`.
- A migration that needs a password for the service account fails with
  `Service account '...' has a wrong password configured and could not log in.` when the configured password does not
  match, and with `... not found, please ensure you have configured the service account correctly.` when the account
  does not exist yet.

## Used by

[Gachnang.Aspire.AppHost](../../Orchestrations/README.md) as the resource `auth-migrator-runner`; references
[Gachnang.Auth.Migrator](../../Modules/Gachnang.Auth/README.md).

## TODOs

- [ ] Test the migration assembly. Ordering, the skip branch, the service account a scope runs under and the schema preflight are unverified; the seeding and idempotency are covered by [AuthRightsMigrationTests](../../Modules/Gachnang.Auth/Tests/Gachnang.Auth.Application.Tests/Integration/Migrator/AuthRightsMigrationTests.cs), which runs `20250820_AuthRights` twice and asserts no duplicated rights or grants. Only the hosted service has unit tests ([AuthMigratorRunnerHostedServiceTests](../../Modules/Gachnang.Auth/Tests/Gachnang.Auth.Application.Tests/Unit/AuthMigratorRunnerHostedServiceTests.cs)).
  - Why: these migrations are the only thing that makes a fresh database usable, they run in production start-up paths, and their ordering is a contract - two scopes or rights registered in the wrong order leave a client that can never be authorised, which no other test in the solution would catch.
