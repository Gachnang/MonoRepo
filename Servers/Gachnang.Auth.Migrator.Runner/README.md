# Gachnang.Auth.Migrator.Runner

_Runs the Auth data migrations as a short-lived console host_

## Introduction

The runner is a `IHost` without a web server. It starts, applies the Auth **data** migrations (rights, roles, OAuth
clients, service accounts) and shuts itself down. Schema migrations are a different mechanism: EF migrations run on
startup of the module hosts through `DbContextMigrator` in
[Gachnang.Core.Persistence](../../Core/Sources/Gachnang.Core.Persistence/README.md), controlled by
`DbContextMigrationOption:MigrateOnStartup`.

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

A class without `[AuthMigration]` is skipped with a warning; a throwing migration is logged as
`Migration '{AuthMigrationName}' failed` and the loop stops.

| Migration                      | Always run | Purpose                                                |
| ------------------------------ | ---------- | ------------------------------------------------------ |
| `20250603_AuthServiceAccount`  | yes        | creates/updates the service account used to run migrations and the accounts in `AuthMigratorOptions:ServiceAccounts` |
| `20250722_AuthClient`          | yes        | registers the OpenIddict clients from `AuthMigratorOptions:Clients` (the Swagger UI client and its redirect uris) |
| `20250820_AuthRights`          | yes        | writes the right catalogue of the module                |
| `20250829_AuthRightMappings`   | yes        | recomputes the resolved `AuthRoleRightMapping` table    |

Every migration in the assembly is marked `alwaysRun: true`, so all four are applied again on each start and the
"already applied, skipping" branch only logs. Their writes are therefore expected to be idempotent upserts.

## Configuration

| Key                                                  | Default | Notes                                                       |
| ---------------------------------------------------- | ------- | ----------------------------------------------------------- |
| `AuthMigratorOptions:ServiceAccountAuthMigratorName` | empty   | the account every migration runs as; must exist after the first run |
| `AuthMigratorOptions:CloseApplicationAfterCompletion` | `true`  | `false` keeps the host alive after the run                  |
| `AuthMigratorOptions:ServiceAccounts__0__*`          | none    | `ServiceAccountName`, `ServiceAccountEmail`, `ServiceAccountPassword`, `ServiceAccountRoles` |
| `AuthMigratorOptions:Clients__0__*`                  | none    | `DisplayName`, `ClientId`, `ClientSecret`, `RedirectUris` and `Permissions` as JSON strings |
| `ConnectionStrings:AuthDbContext`                    | none    | required, like any Auth host                                |

The AppHost fills the account and client values from its parameters (`ServiceAccountAuthMigratorEmail`,
`ServiceAccountAuthMigratorPassword`, `SwaggerOAuthClientId`, `SwaggerOAuthClientSecret`) and passes every registered
Swagger redirect uri as the `RedirectUris` JSON array.

## Running it

```powershell
dotnet run --project Servers/Gachnang.Auth.Migrator.Runner
```

needs a reachable SQL Server with the schema already migrated, plus the environment variables above. In the AppHost it
is the resource `auth-migrator-runner`, started after `AuthDbContext`. The AppHost source carries a note that this
resource currently does not work in Visual Studio 2026
([developercommunity 10979648](https://developercommunity.visualstudio.com/t/10979648)).

### Caveats

- `AuthMigratorRunnerHostedService` ignores the `bool` that `MigrateAsync` returns, so a failed migration is visible in
  the logs (`Migration '...' failed`) but the process still exits with code `0`. Do not gate a pipeline on the exit
  code alone.
- A migration that needs a password for the service account fails with
  `Service account '...' has a wrong password configured and could not log in.` when the configured password does not
  match, and with `... not found, please ensure you have configured the service account correctly.` when the account
  does not exist yet.

## Used by

[Gachnang.Aspire.AppHost](../../Orchestrations/README.md) as the resource `auth-migrator-runner`; references
[Gachnang.Auth.Migrator](../../Modules/Gachnang.Auth/README.md).
