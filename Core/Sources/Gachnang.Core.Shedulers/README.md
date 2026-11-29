# Gachnang.Core.Shedulers

_Hangfire wired the way this repository runs jobs: one server per process, module queues, storage from configuration._

(The project name is spelled `Shedulers`; renaming it would touch every reference, so the name in code stays as it is.)

A module that needs work to happen later or repeatedly depends on this project from its `Application` layer and
registers its queue. It references `Gachnang.Core.Application`, so anything a request can use - unit of work, cache,
localization - is available inside a job too.

## How to use

```csharp
// module Application registration
.AddGachnangCoreShedulers((_, options) => options.Queues = [.. options.Queues, "auth"])

// module Application use
public static IApplicationBuilder UseGachnangAuthApplication(this IApplicationBuilder app)
{
    app.UseGachnangCoreShedulers();
    OpenIddictCleanupJobOptions o = app.ApplicationServices.GetRequiredService<IOptions<OpenIddictCleanupJobOptions>>().Value;
    app.ApplicationServices.GetRequiredService<IRecurringJobManager>().AddOrUpdate<OpenIddictCleanupJob>(
        nameof(OpenIddictCleanupJob),
        job => job.ExecuteAsync(CancellationToken.None),
        o.CronExpression);
    return app;
}
```

| Member                                                        | What it does                                                                                                       |
| ------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `AddGachnangCoreShedulers(Action<IServiceProvider, BackgroundJobServerOptions>? optionsAction = null)` | Chains `AddGachnangCoreApplication()`, configures Hangfire and guarantees **one** `AddHangfireServer` per process. |
| `UseGachnangCoreShedulers()`                                    | Maps the Hangfire dashboard (`MapHangfireDashboard()` inside `UseEndpoints`) and then calls `UseHangfireDashboard()`. Takes **no** parameters - you cannot pass dashboard options through it. |

`Hangfire.AspNetCore` and `Hangfire.SqlServer` are referenced with `PrivateAssets="compile"`, so a consumer gets the
compile-time API (`IRecurringJobManager`, the builder extensions) but not the runtime packages - the host that calls
`UseGachnangCoreShedulers` must reference them itself. `Hangfire.Core` and `Microsoft.Data.SqlClient` flow through.

Hangfire is configured with `UseSimpleAssemblyNameTypeSerializer()` and `UseRecommendedSerializerSettings()`, storage is
`UseSqlServerStorage(configuration.GetConnectionString("Hangfire"))`. The connection string **must** be named
`Hangfire`; without it registration throws `No connection string named 'Hangfire' found in the configuration.` In this
repository the AppHost provides it - the `Hangfire` SQL database resource is named `Gachnang.Hangfire`, see
[Orchestrations](../../../Orchestrations/README.md).

## One server, many registrations

Multiple modules can call `AddGachnangCoreShedulers`, each passing its own `BackgroundJobServerOptions` action. The
first call stores a `List<Action<IServiceProvider, BackgroundJobServerOptions>?>` as a singleton and registers the
server; later calls append their action to that list. The server's configuration action then invokes all of them in
order, so every module's queues are served by the single server instead of starting one server per module - which would
run the same jobs in parallel.

Consequence: a module that adds a queue only sees its jobs executed in a process that registers that module's
`Application`. A job queued into a queue nobody serves stays pending forever.

## Writing a job

`OpenIddictCleanupJob` in `Modules/Gachnang.Auth/Sources/Gachnang.Auth.Application/Shedulers/OpenIddictCleanupJob.cs` is
the reference. The parts that matter:

1. **Own scope.** A job runs outside a request, so there is no ambient DI scope: create one
   (`_serviceProvider.CreateAsyncScope()`) and resolve everything from it, including `IAuthUnitOfWork`.
2. **No authentication state.** Nothing populates `IAuthenticationState`; a job that writes on behalf of a user must set
   that state explicitly for its scope, and must not assume a tenant.
3. **Filters off, inside the method.** Background work that spans tenants needs
   `unitOfWork.DatabaseFilters.SoftDelete.Disable()` / `OwnedByUser.Disable()` / `OwnedByTenant.Disable()` as
   method-scoped `IDisposable`s - see
   [CONVENTION.md - Query filters](../../../CONVENTION.md#query-filters-soft-delete-tenant-owner).
4. **Queue attribute.** `[Queue("auth")]` on the method pins it to the module's queue, matching what the registration
   above adds.
5. **Traceability.** Start an `Activity` and add an event per step, with counts as tags; log start, per-step results and
   completion.
6. **Aggregate, do not swallow.** Each step catches into a list through one handler: cancellation
   (`OperationCanceledException`, `TaskCanceledException`) is dropped, an incoming `AggregateException` is flattened into
   its inner exceptions, anything else is appended. The job throws a single `AggregateException` at the end so Hangfire
   marks the attempt failed and applies its retry policy.

## Dashboard

`UseGachnangCoreShedulers()` exposes the dashboard at Hangfire's default path `/hangfire` and accepts no options -
neither a path nor `DashboardOptions.Authorization`. The protection you get is therefore Hangfire's own default: its
built-in authorization filter permits **local requests only**, so a request from another machine or a container network
is rejected, and nothing here adds a rule that would allow it.

That is enough for local development and for the Aspire topology, but it is not application authorization - do not treat
the core registration as "the dashboard is protected" if a host is ever exposed beyond the cluster, since the only way to
open or tighten it is to stop calling this method and map the dashboard in the host with explicit `DashboardOptions`.

## Used by

`Gachnang.Auth.Application` (queue `auth`, the `OpenIddictCleanupJob` recurring job) and therefore every server that
hosts the auth module.

## TODOs

- [ ] Accept dashboard options. `UseGachnangCoreShedulers()` has no overload for the dashboard path or its options, so a host cannot authorise, move or restrict the dashboard without calling Hangfire itself.
  - Why: the dashboard is local-requests-only by default, which is correct on a developer machine and means no dashboard at all in a container, and the escape hatch this README offers is to stop calling the core method - which also drops the server registration the host still needs.
- [ ] Make storage and enablement configurable. The storage is SQL Server and nothing else, and a host without a `Hangfire` connection string gets `No connection string named 'Hangfire' found in the configuration.` at startup.
  - Why: a host that schedules no work still has to carry a Hangfire database to boot, and an integration test or a container without SQL Server cannot start at all; an option to choose the storage, or to switch the whole feature off, is what makes the project usable outside the development orchestrator.
- [ ] Add a test project. The promise of one server per process, however many modules call in, is untested, and so is the queue registration a module passes in.
  - Why: two servers in one process run every job twice, and the protection is a register-once trick a later refactor can undo without any test failing; a queue name that no server listens to is the other silent failure, and neither is visible from the code that causes it.
- [ ] Provide a recurring-job helper. Each module reaches for the recurring job manager itself and picks its own queue name.
  - Why: a job scheduled into a queue no server serves never runs and never reports a problem, which this README warns about in prose; a helper that takes the queue from the same place the server list is built would make the mistake impossible instead of undocumented.
- [ ] Decide on the misspelled project name. `Shedulers` is spelled wrong and the README says it stays.
  - Why: the misspelling is in the namespace, the assembly name and the registration method every host calls, so the cost of renaming rises with each module that adopts it, and the point at which it stops being cheap has to be chosen deliberately rather than by default.
