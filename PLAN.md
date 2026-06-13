# AsyncJobDemo — Implementation Plan

## Context

Extract the AsyncJob distributed job execution system from the Bellight source app into a fully
self-contained demo that lives in `AsyncJobDemo/` at the repo root. The demo replaces:
- MongoDB → EF Core + PostgreSQL
- `IRepository` / `IMongoRepository` → new `IJobRepository` / `IWorkerHealthRepository`
- `IMessageBusFactory` (AMQP wrapper) → new `IJobQueue` / `IJobSubscriber` (RabbitMQ.Client)
- Wolverine bus → direct in-process calls
- Azure SignalR → HTTP polling in the Angular frontend

The goal is a reference implementation that can be moved to its own repo.

---

## Source files being ported

All live under `backend/`:

| Source | Location |
|---|---|
| Core models/services | `Common/Bellight.Common/AsyncJobs/*.cs` |
| BackgroundJobBase | `Common/Bellight.BackgroundJobBase/*.cs` |
| Scheduler actions | `Bellight.Scheduler/Actions/*.cs`, `Services/*.cs` |
| ScheduleExecutionJob | `Bellight.Scheduler/ScheduleExecutionJob.cs` |
| Worker | `Bellight.Worker/Worker.cs` |
| API endpoints | `Bellight.Web.Api/Features/AsyncJobs/AsyncJobsEndpoints.cs` |
| Frontend | `frontend/src/app/admin/jobs/*.ts/.html/.scss` |

---

## New abstractions required

### In `AsyncJobDemo.Core`

```csharp
// Replaces IRepository<JobDefinition,string> + IMongoRepository<JobDefinition>
public interface IJobRepository
{
    Task<JobDefinition> CreateAsync(JobDefinition job, CancellationToken ct = default);
    Task<JobDefinition?> GetByIdAsync(string id, CancellationToken ct = default);
    Task UpdateStatusAsync(string id, string status, DateTimeOffset? startedAt = null,
        DateTimeOffset? completedAt = null, string? errorMessage = null,
        string? errorDetails = null, CancellationToken ct = default);
    Task UpdateSchedulingAsync(string id, string status, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<JobDefinition>> GetActiveJobsAsync(CancellationToken ct = default);
    Task<IEnumerable<JobDefinition>> GetByStatusAsync(string status, int limit = 10_000,
        CancellationToken ct = default);
}

// Replaces IMongoRepository<WorkerHealthRecord>
public interface IWorkerHealthRepository
{
    Task UpsertAsync(WorkerHealthRecord record, CancellationToken ct = default);
    Task<IEnumerable<WorkerHealthRecord>> GetAllAsync(CancellationToken ct = default);
}

// Replaces IMessageBusFactory (publish side)
public interface IJobQueue
{
    Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default);
}

// Replaces IMessageBusFactory (subscribe side) — used by SubscriptionWorkerBase
public interface IJobSubscriber
{
    IDisposable Subscribe(string queueName, Func<string, Task> handler);
}

// Replaces direct Quartz usage in Scheduler.cs
public interface IJobScheduler
{
    Task ScheduleAsync(JobDefinition job, CancellationToken ct = default);
    Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
    Task DeleteAsync(string jobId, CancellationToken ct = default);
    Task LoadActiveJobsAsync(CancellationToken ct = default);
}

// Simplified ISessionUserService replacement
public interface IJobUserContext
{
    string? GetCurrentUserName();
}
```

---

## Project structure to create

```
AsyncJobDemo/
├── AsyncJobDemo.sln
├── src/
│   ├── AsyncJobDemo.Core/
│   ├── AsyncJobDemo.BackgroundJobBase/
│   ├── AsyncJobDemo.EntityFramework/
│   ├── AsyncJobDemo.RabbitMq/
│   ├── AsyncJobDemo.Quartz/
│   ├── AsyncJobDemo.Jobs/
│   ├── AsyncJobDemo.Api/
│   ├── AsyncJobDemo.Scheduler/
│   ├── AsyncJobDemo.Worker/
│   └── AsyncJobDemo.AppHost/
└── AsyncJobDemo.Frontend/
```

---

## Implementation phases

### Phase 1 — Solution scaffold

1. Create `AsyncJobDemo/AsyncJobDemo.sln`
2. Create 10 `.csproj` files (one per project). Key NuGet references:
   - `Core`: none (pure abstractions + System.ComponentModel.DataAnnotations)
   - `BackgroundJobBase`: → `Core`; `Microsoft.Extensions.Hosting.Abstractions`
   - `EntityFramework`: → `Core`; `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL`
   - `RabbitMq`: → `Core`; `RabbitMQ.Client`
   - `Quartz`: → `Core`, `BackgroundJobBase`; `Quartz`, `Quartz.Extensions.DependencyInjection`
   - `Jobs`: → `Core`
   - `Api`: → `Core`, `EntityFramework`, `RabbitMq`, `Jobs`; `Microsoft.AspNetCore.App`
   - `Scheduler`: → `Core`, `BackgroundJobBase`, `EntityFramework`, `RabbitMq`, `Quartz`, `Jobs`
   - `Worker`: → `Core`, `BackgroundJobBase`, `EntityFramework`, `RabbitMq`, `Jobs`
   - `AppHost`: `Aspire.Hosting.AppHost`, project refs to Api/Scheduler/Worker

---

### Phase 2 — `AsyncJobDemo.Core`

**Copy verbatim (namespace only):**
- `IAsyncJob.cs`, `IAsyncJobService.cs`, `ISchedulingJobService.cs`, `AsyncJobAttribute.cs`
- `JobStatus.cs`, `RecurringOptions.cs`
- `JobMetadata.cs`, `IJobMetadataRegistry.cs`, `JobMetadataRegistry.cs`
- `AsyncJobConstants.cs`, `NoArgs.cs`, `TriggerSources.cs`, `ScheduleActionType.cs`
- `JobException.cs`, `JobArgsValidationException.cs`, `JobArgsValidationError.cs`

**New files:**
- `Abstractions/IJobRepository.cs`
- `Abstractions/IWorkerHealthRepository.cs`
- `Abstractions/IJobQueue.cs`
- `Abstractions/IJobSubscriber.cs`
- `Abstractions/IJobScheduler.cs`
- `Abstractions/IJobUserContext.cs` — `string? GetCurrentUserName()`

**Rewrite (remove infrastructure deps):**
- `Models/JobDefinition.cs` — drop `[MongoCollection]`, `[BsonIgnoreExtraElements]`, `MongoTrackedBaseEntity`. Make plain POCO. Id = `string`, set to `Guid.NewGuid().ToString()` in constructor. Add `CreatedAt = DateTimeOffset.UtcNow` property.
- `Models/WorkerHealthRecord.cs` — drop MongoDB attrs. Plain POCO with `WorkerId` as the logical key (not MongoDB `Id`).
- `Services/AsyncJobService.cs` — swap `IRepository<JobDefinition,string>` → `IJobRepository`; `IMessageBusFactory` → `IJobQueue`; remove `configuration.GetQueuePrefix()` (use `AsyncJobConstants.*` directly); `IJobUserContext` stays but simplified. In `StartScheduledJobAsync()`: replace `jobRepository.UpdateAsync(...update => ...)` with `IJobRepository.UpdateSchedulingAsync()`.
- `Services/SchedulingJobService.cs` — swap `IMongoRepository<JobDefinition>` → `IJobRepository`; `IMessageBusFactory` → `IJobQueue`; rewrite `GetActiveJobsAsync()` without MongoDB filter builders (uses `IJobRepository.GetActiveJobsAsync()`).

**Extension:**
- `Extensions/ServiceCollectionExtensions.cs` — registers `IJobMetadataRegistry`, `IAsyncJobService`, `ISchedulingJobService`, `IJobUserContext` (default null-returning impl)

---

### Phase 3 — `AsyncJobDemo.BackgroundJobBase`

**Copy verbatim:** `WorkerState.cs`, `BellightWorkerException.cs`, `IWorkerHealthNotifier.cs`

**Rewrite:**
- `SubscriptionOptions.cs` — drop `MessageBusType SubscriptionType` (no longer needed). Keep `string Topic`, `string? InstanceName`, `string JobName`.
- `SubscriptionWorkerBase.cs` — major changes:
  - Inject `IJobSubscriber` instead of `IMessageBusFactory`
  - Inject `IWorkerHealthRepository` + `IEnumerable<IWorkerHealthNotifier>` directly for health ticks
  - Remove `IMessageBus` (Wolverine) dependency
  - `HealthCheckTick()`: call `IWorkerHealthRepository.UpsertAsync()` then call each notifier directly (no Wolverine command/handler round-trip)
  - `StartSubscription()`: call `IJobSubscriber.Subscribe(topic, OnMessageReceived)`
- `WorkerHealthTickHandler.cs` — simplified: inject `IWorkerHealthRepository` + `IEnumerable<IWorkerHealthNotifier>`. Keep same `Handle()` logic but via the new interfaces. (Still used from tests / optional re-use.)
- Remove `WorkerHealthTickCommand.cs` (Wolverine record, no longer needed — health tick is direct)
- Remove `WorkerSessionUserService.cs` (ISessionUserService removed from demo)
- `NullWorkerHealthNotifier.cs` — new: `IWorkerHealthNotifier` no-op default
- `Extensions/ServiceCollectionExtensions.cs` — registers `WorkerState`, `NullWorkerHealthNotifier`

---

### Phase 4 — `AsyncJobDemo.EntityFramework`

**New files:**
- `AsyncJobDbContext.cs` — `DbSet<JobDefinition>` + `DbSet<WorkerHealthRecord>`; `OnModelCreating` configures PKs, column names, indexes (Status index on JobDefinitions)
- `Repositories/EfJobRepository.cs` — implements `IJobRepository`. `GetActiveJobsAsync()` replicates the MongoDB filter logic in LINQ: active statuses + (RunAt >= now OR (CronPattern not null AND RecurringEndDate >= now or null))
- `Repositories/EfWorkerHealthRepository.cs` — implements `IWorkerHealthRepository`. `UpsertAsync()` uses `ExecuteUpdateAsync` or find-then-add pattern
- `Migrations/` — generated via `dotnet ef migrations add Initial`
- `Extensions/ServiceCollectionExtensions.cs` — `AddAsyncJobEF(connectionString)` registers DbContext + both repositories

---

### Phase 5 — `AsyncJobDemo.RabbitMq`

**New files:**
- `RabbitMqOptions.cs` — `string Host`, `int Port = 5672`, `string Username`, `string Password`
- `RabbitMqJobQueue.cs` — implements both `IJobQueue` + `IJobSubscriber`:
  - Singleton; holds `IConnection` created once from `RabbitMqOptions`
  - `PublishAsync()`: opens a channel, declares queue (durable), publishes serialized JSON body
  - `Subscribe()`: opens a channel, declares queue, registers `AsyncEventingBasicConsumer`; returns `IDisposable` that cancels the consumer tag
- `Extensions/ServiceCollectionExtensions.cs` — `AddRabbitMqJobQueue(opts)` registers as singletons for both interfaces

---

### Phase 6 — `AsyncJobDemo.Quartz`

**Port from `Bellight.Scheduler` with namespace changes:**
- `ScheduleExecutionJob.cs` — swap `IRepository<JobDefinition,string>` → `IJobRepository`; rest unchanged
- `QuartzJobHelper.cs` — copy verbatim (namespace change only); keep all cron/one-time trigger logic
- `IQuartzJobHelper.cs` — copy verbatim

**New:**
- `QuartzJobScheduler.cs` — implements `IJobScheduler`:
  - `ScheduleAsync()` → calls `jobHelper.CreateJob()` + `CreateTrigger()` → `quartzScheduler.ScheduleJob()` + `IJobRepository.UpdateSchedulingAsync(Scheduled)`
  - `UpdateAsync()` → delete then re-add (mirrors current `UpdateSchedulingJobAction`)
  - `DeleteAsync()` → unschedule + delete Quartz job
  - `LoadActiveJobsAsync()` → `IJobRepository.GetActiveJobsAsync()` → foreach `ScheduleAsync()`
- `Extensions/ServiceCollectionExtensions.cs` — `AddQuartzJobScheduler()` registers `IQuartzJobHelper`, `QuartzJobScheduler` as `IJobScheduler`, configures `AddQuartz()` + `AddQuartzHostedService()`

---

### Phase 7 — `AsyncJobDemo.Jobs`

Three demo jobs, all `[AsyncJob]`-decorated, all in namespace `AsyncJobDemo.Jobs`:

- `DemoJob.cs` — `AsyncJob<NoArgs>`, logs a message and completes
- `CounterJob.cs` — `AsyncJob<CounterArgs>`, iterates N times with 500ms delay logging each
- `SlowJob.cs` — `AsyncJob<SlowJobArgs>`, delays then completes

- `ServiceCollectionExtensions.cs` — registers all three jobs via `AddScoped<DemoJob>()` etc.

---

### Phase 8 — `AsyncJobDemo.Api`

**`Program.cs`:** Minimal API host; no auth; Aspire service defaults; registers EF, RabbitMq, Core services, Jobs; maps endpoint group `"/api"`.

**`Features/AsyncJobs/`:**
- Domain handler inlines (no separate Domain project for the demo):
  - `GetJobExecutionsHandler` — queries `IJobRepository.GetByStatusAsync()`
  - `GetWorkersHandler` — queries `IWorkerHealthRepository.GetAllAsync()`
  - `CreateScheduledJobHandler` — calls `ISchedulingJobService.CreateOneTimeAsync()`
  - `CreateRecurringJobHandler` — calls `ISchedulingJobService.CreateRecurringAsync()`
- `AsyncJobsEndpoints.cs` — convert Wolverine HTTP → `MapGroup("/jobs")` minimal API. Drop `[PermissionAuthorize]`. Map:
  - `GET /jobs` — job metadata
  - `GET /jobs/schemas` — job arg schemas
  - `POST /jobs` — fire-and-forget
  - `GET /jobs/executions?status=` — job list
  - `GET /jobs/workers` — worker health
  - `POST /jobs/scheduled` — one-time
  - `POST /jobs/recurring` — recurring
- `HttpContextJobUserContext.cs` — `IJobUserContext` reading `IHttpContextAccessor`

---

### Phase 9 — `AsyncJobDemo.Scheduler`

**`Program.cs`:** Similar to source `Bellight.Scheduler/Program.cs` without Wolverine/SignalR. Registers EF, RabbitMq, Quartz, Core services, Jobs; configures `SubscriptionOptions`; `AddHostedService<Scheduler>()`.

**`Scheduler.cs`:** Port of source. Same action-dictionary dispatch pattern. `OnStart()` calls `IJobScheduler.LoadActiveJobsAsync()` instead of inline Quartz scheduling.

**`Actions/`:** Copy `AddSchedulingJobAction`, `UpdateSchedulingJobAction`, `DeleteSchedulingJobAction`:
- `AddSchedulingJobAction` — swap `ISchedulerFactory` + `IRepository` → `IJobScheduler`. Call `IJobScheduler.ScheduleAsync()`.
- `DeleteSchedulingJobAction` — swap → `IJobScheduler.DeleteAsync()`
- `UpdateSchedulingJobAction` — swap → `IJobScheduler.UpdateAsync()`

---

### Phase 10 — `AsyncJobDemo.Worker`

**`Program.cs`:** No Wolverine. Registers EF, RabbitMq, Core, Jobs services; `AddHostedService<Worker>()`.

**`Worker.cs`:** Port of source. Remove Wolverine `IMessageBus`; replace `messageBus.SendAsync(new UpdateJobStatusCommand(...))` with direct `IJobRepository.UpdateStatusAsync(...)` calls. Keep OpenTelemetry activity scope logic (or simplify to plain try/catch if ActivityScope is not available).

---

### Phase 11 — `AsyncJobDemo.AppHost`

**`Program.cs`:**
```csharp
var postgres = builder.AddPostgres("postgres").AddDatabase("asyncjobs");
var rabbitmq = builder.AddRabbitMQ("rabbitmq");
var api = builder.AddProject<Projects.AsyncJobDemo_Api>("api")
    .WithReference(postgres).WithReference(rabbitmq);
var scheduler = builder.AddProject<Projects.AsyncJobDemo_Scheduler>("scheduler")
    .WithReference(postgres).WithReference(rabbitmq);
var worker = builder.AddProject<Projects.AsyncJobDemo_Worker>("worker")
    .WithReference(postgres).WithReference(rabbitmq);
var frontend = builder.AddNpmApp("frontend", "../AsyncJobDemo.Frontend")
    .WithReference(api).WithHttpEndpoint(port: 4200, env: "PORT");
```

---

### Phase 12 — `AsyncJobDemo.Frontend`

New Angular 20 standalone app (not embedded in source app).

**New files:**
- `angular.json` — project named `async-job-demo`, port 4200
- `package.json` — Angular 20, Angular Material, RxJS only (no MSAL, no SignalR, no ngx-toastr)
- `proxy.conf.json` — proxies `/api/*` → API service
- `src/app/app.config.ts` — `provideHttpClient()`, `provideAnimations()`, `provideRouter()`
- `src/app/app.component.ts` — minimal shell with `<router-outlet>`
- `src/app/app.routes.ts` — single route `'' → JobsDashboardComponent`
- `src/environments/environment.ts` — `apiUrl: '/api'`

**Copy from `frontend/src/app/admin/jobs/` (import path changes only):**
- `admin-jobs.models.ts`
- `cron-builder.util.ts`
- `job-list.component.ts/.html/.scss`
- `worker-health-panel.component.ts/.html/.scss`
- `trigger-job-dialog.component.ts/.html/.scss`
- `schedule-builder.component.ts/.html/.scss`
- `error-detail-dialog.component.ts/.html/.scss`

**Rewrite:**
- `admin-jobs.service.ts` — drop SignalR subscriptions; replace with `interval(5000).pipe(switchMap(...forkJoin calls...))` polling. Replace `ngx-toastr` injection with Angular Material `MatSnackBar`. Keep all BehaviorSubjects and HTTP methods.
- `jobs-dashboard.component.ts/.html/.scss` — remove `SignalR` init, remove `ToastrService` import, use `MatSnackBar`. Remove auth guard reference.

---

## Key non-obvious decisions

1. **`IJobSubscriber` is a new interface in `Core`** not mentioned in the research doc — needed to keep `SubscriptionWorkerBase` in `BackgroundJobBase` (which only depends on `Core`) without a direct RabbitMQ.Client reference.

2. **Health tick is direct, not command-based.** `SubscriptionWorkerBase.HealthCheckTick()` directly calls `IWorkerHealthRepository.UpsertAsync()` + each `IWorkerHealthNotifier`. No `WorkerHealthTickCommand`/Wolverine round-trip.

3. **`SchedulingJobService.GetActiveJobsAsync()`** must rewrite the MongoDB filter logic in pure LINQ for the EF implementation. The query: `Status IN (queued, scheduled, schedule-queued, running) AND (RunAt >= now OR (CronPattern != null AND (RecurringEndDate >= now OR RecurringEndDate == null)))`.

4. **EF migrations** are run against the live PostgreSQL container. Run `dotnet ef migrations add Initial --project AsyncJobDemo.EntityFramework --startup-project AsyncJobDemo.Api` after Phase 4, then `dotnet ef database update` or apply in `Api/Program.cs` via `dbContext.Database.MigrateAsync()`.

5. **`WorkerHealthRecord` PK**: In MongoDB it inherits `MongoTrackedBaseEntity.Id`. In EF, use `WorkerId` as the string primary key directly (matches the upsert-by-WorkerId pattern).

6. **`JobDefinition.ToJson()`** — extension method that `JsonSerializer.Serialize()` the instance. Lives in `Core/Extensions/JobDefinitionExtensions.cs`.

---

## Verification

1. `dotnet build AsyncJobDemo/AsyncJobDemo.sln` — zero errors
2. `dotnet run --project AsyncJobDemo/src/AsyncJobDemo.AppHost` — Aspire dashboard shows all 4 services healthy
3. `POST http://localhost:<api-port>/api/jobs` with `{ "jobKey": "demo-job" }` → 200 with `{ "id": "..." }`
4. Worker console shows `DemoJob` executing and completing; DB row updated to `completed`
5. `GET /api/jobs/executions?status=completed` returns the completed job
6. `POST /api/jobs/recurring` with a cron pattern → Scheduler console shows Quartz trigger registered
7. Open Angular frontend at `http://localhost:4200` — jobs dashboard shows data, polling refreshes every 5s
8. `POST /api/jobs` with `jobKey: "slow-job"` → running row appears; after delay, moves to completed
