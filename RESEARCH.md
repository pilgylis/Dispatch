# AsyncJob Demo — Research & Architecture Design

## Goal

Extract the AsyncJob distributed job execution system from an existing application into a self-contained,
standalone demo application that can be moved to its own repo and used as a reference
implementation for other projects.

The demo replaces MongoDB (via the application's custom data layer) with Entity Framework Core +
PostgreSQL, and replaces all application-specific library references with either standard .NET
abstractions or purpose-built mini-libraries.

---

## Current Architecture (Source Application)

```
┌─────────────────────────────────────────────────────────────────┐
│  SourceApp.Api  (REST endpoints)                                │
│    POST /jobs        →  IAsyncJobService.StartAsync()           │
│    POST /jobs/scheduled  →  ISchedulingJobService               │
│    POST /jobs/recurring  →  ISchedulingJobService               │
└───────────────────────────────┬─────────────────────────────────┘
                                │ RabbitMQ "worker" queue
                                ▼
┌──────────────────────────────────────────────────────────────────┐
│  SourceApp.Worker  (BackgroundService)                           │
│    Subscribes to "worker" queue                                  │
│    Resolves IAsyncJob from DI, executes it                       │
│    Sends UpdateJobStatusCommand via Wolverine bus                │
└───────────────────────────────┬──────────────────────────────────┘
                                │ Wolverine command bus
                                ▼
┌──────────────────────────────────────────────────────────────────┐
│  UpdateJobStatusHandler  (in SourceApp.Domain)                   │
│    Updates MongoDB JobDefinition record                          │
│    Pushes status update to SignalR clients                       │
└──────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────────┐
│  SourceApp.Scheduler  (BackgroundService)                        │
│    On startup: loads all active jobs from MongoDB → Quartz       │
│    Subscribes to "scheduler" queue                               │
│    Receives JobDefinition → dispatches to ISchedulerAction       │
│    At fire time: Quartz calls ScheduleExecutionJob               │
│        → IAsyncJobService.StartScheduledJobAsync()               │
└──────────────────────────────────────────────────────────────────┘
```

### Key infrastructure dependencies in the current code

| Component | Current dependency | Problem for standalone |
|---|---|---|
| `AsyncJobService` | `IRepository<JobDefinition, string>` (SourceApp.DataManagement) | Application-specific generic |
| `SchedulingJobService` | `IMongoRepository<JobDefinition>` | MongoDB-specific |
| `WorkerHealthTickHandler` | `IMongoRepository<WorkerHealthRecord>` | MongoDB-specific |
| `SubscriptionWorkerBase` | `IMessageBusFactory` (SourceApp.MessageBus.Abstractions) | Application-specific AMQP wrapper |
| `AsyncJobService` | `IMessageBusFactory` | Same |
| `AppJobUserContext` | `ISessionUserService` (SourceApp.Common.Misc) | Application-specific |
| `AddBaseServices()` | Configures Redis, MongoDB, Azure OpenAI | Too much, over-scoped |
| `Worker.cs` | `UpdateJobStatusCommand` via Wolverine bus | Wolverine dependency |
| `Scheduler.cs` | `IAsyncJobService.StartScheduledJobAsync()` | Fine — own interface |
| Health notifications | `IWorkerHealthNotifier` → SignalR | Azure SignalR Management dependency |

---

## Proposed Demo Architecture

### Abstraction replacements

| Current | Replacement | Notes |
|---|---|---|
| `IRepository<JobDefinition, string>` | **`IJobRepository`** (new interface) | Defined in core library |
| `IMongoRepository<JobDefinition>` | **`IJobRepository`** (EF implementation) | EF Core + PostgreSQL |
| `IMongoRepository<WorkerHealthRecord>` | **`IWorkerHealthRepository`** (new interface) | EF implementation |
| `IMessageBusFactory` | **`IJobQueue`** (new interface) | Simple publish abstraction |
| `ISessionUserService` | **`IJobUserContext`** simplified | Already an interface, just decouple |
| Wolverine bus (UpdateJobStatus) | **Direct `IJobRepository` call** in Worker | No inter-process indirection needed |
| `[MongoCollection]` attribute | EF entity configuration | Mapped via `OnModelCreating` |
| `SourceApp.MessageBus.Amqp` | **RabbitMQ.Client** or **MassTransit** | *Decision needed — see Open Questions* |
| Quartz (direct usage in Scheduler) | **`IJobScheduler`** (new interface) | Quartz implementation in `AsyncJobDemo.Quartz` |
| `Microsoft.Azure.SignalR.Management` | **Optional** — see Open Questions | |
| Redis caching | **Drop from demo** | Not core to AsyncJob feature |

---

## Proposed Project Structure

```
AsyncJobDemo/
├── AsyncJobDemo.sln
│
├── src/
│   ├── AsyncJobDemo.Core/               ← Core library (was SourceApp.Common/AsyncJobs)
│   │   ├── Abstractions/
│   │   │   ├── IAsyncJob.cs
│   │   │   ├── IJobRepository.cs        ← NEW: replaces IMongoRepository<JobDefinition>
│   │   │   ├── IWorkerHealthRepository.cs  ← NEW
│   │   │   ├── IJobQueue.cs             ← NEW: replaces IMessageBusFactory
│   │   │   ├── IJobScheduler.cs         ← NEW: replaces direct Quartz usage
│   │   │   └── IJobUserContext.cs
│   │   ├── Models/
│   │   │   ├── JobDefinition.cs
│   │   │   ├── JobStatus.cs
│   │   │   ├── WorkerHealthRecord.cs
│   │   │   ├── RecurringOptions.cs
│   │   │   ├── NoArgs.cs
│   │   │   └── AsyncJobConstants.cs
│   │   ├── Services/
│   │   │   ├── AsyncJobService.cs
│   │   │   ├── SchedulingJobService.cs
│   │   │   ├── JobMetadataRegistry.cs
│   │   │   └── JobMetadata.cs
│   │   ├── Attributes/
│   │   │   └── AsyncJobAttribute.cs
│   │   ├── Exceptions/
│   │   │   ├── JobException.cs
│   │   │   └── JobArgsValidationException.cs
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── AsyncJobDemo.BackgroundJobBase/  ← Background service infra (was SourceApp.BackgroundJobBase, slimmed)
│   │   ├── SubscriptionWorkerBase.cs
│   │   ├── SubscriptionOptions.cs
│   │   ├── WorkerState.cs
│   │   ├── WorkerHealthTickHandler.cs
│   │   ├── IWorkerHealthNotifier.cs     ← Kept as interface; NullWorkerHealthNotifier as default
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── AsyncJobDemo.EntityFramework/    ← EF Core + PostgreSQL implementations
│   │   ├── AsyncJobDbContext.cs
│   │   ├── Repositories/
│   │   │   ├── EfJobRepository.cs
│   │   │   └── EfWorkerHealthRepository.cs
│   │   ├── Migrations/
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── AsyncJobDemo.RabbitMq/           ← RabbitMQ IJobQueue implementation
│   │   ├── RabbitMqJobQueue.cs
│   │   ├── RabbitMqOptions.cs
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── AsyncJobDemo.Quartz/             ← Quartz IJobScheduler implementation
│   │   ├── QuartzJobScheduler.cs
│   │   ├── ScheduleExecutionJob.cs      ← Quartz IJob that fires IAsyncJobService at cron time
│   │   ├── QuartzJobHelper.cs
│   │   └── Extensions/
│   │       └── ServiceCollectionExtensions.cs
│   │
│   ├── AsyncJobDemo.Api/                ← REST API (was SourceApp.Api, AsyncJobs endpoints)
│   │   ├── Program.cs
│   │   ├── Features/
│   │   │   └── AsyncJobs/
│   │   │       └── AsyncJobsEndpoints.cs
│   │   └── appsettings.json
│   │
│   ├── AsyncJobDemo.Scheduler/          ← Scheduler process (was SourceApp.Scheduler)
│   │   ├── Program.cs                   ← Depends on IJobScheduler, not Quartz directly
│   │   ├── Scheduler.cs
│   │   ├── Actions/
│   │   │   ├── ISchedulerAction.cs
│   │   │   ├── AddSchedulingJobAction.cs
│   │   │   ├── UpdateSchedulingJobAction.cs
│   │   │   └── DeleteSchedulingJobAction.cs
│   │   └── appsettings.json
│   │
│   ├── AsyncJobDemo.Worker/             ← Job executor (was SourceApp.Worker)
│   │   ├── Program.cs
│   │   ├── Worker.cs
│   │   └── appsettings.json
│   │
│   └── AsyncJobDemo.Jobs/               ← Demo job implementations (was SourceApp.Jobs)
│       ├── ServiceCollectionExtensions.cs
│       ├── Demo/
│       │   ├── DemoJob.cs               ← AsyncJob<NoArgs>, just logs
│       │   └── CounterJob.cs            ← AsyncJob<CounterArgs>, logs N iterations
│       └── SlowJob/
│           └── SlowJob.cs               ← AsyncJob<SlowJobArgs>, delays then completes
│
├── AsyncJobDemo.Frontend/               ← Angular 20 SPA
│   ├── src/app/jobs/                    ← Copied + adapted from source app admin/jobs/
│   │   ├── admin-jobs.service.ts        ← Polling replaces SignalR
│   │   ├── admin-jobs.models.ts
│   │   ├── cron-builder.util.ts
│   │   ├── jobs-dashboard.component.*
│   │   ├── job-list.component.*
│   │   ├── worker-health-panel.component.*
│   │   ├── trigger-job-dialog.component.*
│   │   ├── schedule-builder.component.*
│   │   └── error-detail-dialog.component.*
│   ├── src/app/app.config.ts
│   ├── src/app/app.component.ts
│   ├── src/app/app.routes.ts
│   ├── src/environments/environment.ts
│   ├── angular.json
│   ├── package.json
│   └── proxy.conf.json
│
└── AppHost/                             ← .NET Aspire orchestration
    ├── Program.cs                       ← Wires: PostgreSQL, RabbitMQ, Api, Scheduler, Worker
    └── AsyncJobDemo.AppHost.csproj
```

---

## Dependency Graph

```
AsyncJobDemo.Core
    ← AsyncJobDemo.BackgroundJobBase
    ← AsyncJobDemo.EntityFramework
    ← AsyncJobDemo.RabbitMq
    ← AsyncJobDemo.Jobs
    ← AsyncJobDemo.Api
    ← AsyncJobDemo.Scheduler
    ← AsyncJobDemo.Worker

AsyncJobDemo.BackgroundJobBase
    ← AsyncJobDemo.Scheduler
    ← AsyncJobDemo.Worker

AsyncJobDemo.EntityFramework + AsyncJobDemo.RabbitMq
    ← AsyncJobDemo.Api
    ← AsyncJobDemo.Scheduler
    ← AsyncJobDemo.Worker

AsyncJobDemo.Quartz
    ← AsyncJobDemo.Scheduler

AsyncJobDemo.Jobs
    ← AsyncJobDemo.Worker
```

---

## Key Generalization Work

### 1. `IJobRepository` — replaces `IMongoRepository<JobDefinition>`

```csharp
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
```

EF implementation: `EfJobRepository` backed by `AsyncJobDbContext`.

### 2. `IWorkerHealthRepository` — replaces `IMongoRepository<WorkerHealthRecord>`

```csharp
public interface IWorkerHealthRepository
{
    Task UpsertAsync(WorkerHealthRecord record, CancellationToken ct = default);
    Task<IEnumerable<WorkerHealthRecord>> GetAllAsync(CancellationToken ct = default);
}
```

### 3. `IJobQueue` — replaces `IMessageBusFactory`

```csharp
public interface IJobQueue
{
    Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default);
}
```

RabbitMQ implementation: `RabbitMqJobQueue` (using `RabbitMQ.Client`).

### 4. Eliminate Wolverine for job status updates

In the current Worker, job completion triggers a Wolverine command (`UpdateJobStatusCommand`)
which is handled in `SourceApp.Domain`. In the demo, the Worker will call `IJobRepository`
directly to update status — no inter-process messaging needed for this.

The only cross-process messaging required is:
- API → Worker (enqueue jobs to "worker" queue)
- API → Scheduler (enqueue schedule requests to "scheduler" queue)
- Scheduler → Worker (at fire time, enqueue job execution to "worker" queue)

### 5. `IJobScheduler` — replaces direct Quartz usage in `Scheduler.cs`

```csharp
public interface IJobScheduler
{
    Task ScheduleAsync(JobDefinition job, CancellationToken ct = default);
    Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
    Task DeleteAsync(string jobId, CancellationToken ct = default);
    Task LoadActiveJobsAsync(CancellationToken ct = default); // called on Scheduler startup
}
```

`QuartzJobScheduler` in `AsyncJobDemo.Quartz` is the default implementation. `Scheduler.cs` depends only on `IJobScheduler` — it has no direct Quartz reference. This mirrors the same pattern as `IJobQueue` / `RabbitMqJobQueue`.

Alternative implementations this enables:

| Implementation | When useful |
|---|---|
| `QuartzJobScheduler` | Production — persistent, clustered, battle-tested |
| `InMemoryJobScheduler` | Unit/integration tests — no DB, no Quartz setup |
| `NullJobScheduler` | Apps that only use fire-and-forget, no scheduling needed |

`ScheduleExecutionJob` (the Quartz `IJob` that fires `IAsyncJobService` at cron time) and `QuartzJobHelper` move from `AsyncJobDemo.Scheduler` into `AsyncJobDemo.Quartz`.

### 7. Remove `AppJobUserContext`, simplify to `IJobUserContext`

```csharp
public interface IJobUserContext
{
    string? GetCurrentUserName();
}
```

Default no-op implementation returns `null` (system trigger). API can register an
`HttpContextJobUserContext` reading from `IHttpContextAccessor`.

### 8. `IWorkerHealthNotifier` — default no-op

The interface is kept so SignalR (or any real-time push) can be wired in. The default
registration is `NullWorkerHealthNotifier` (no-op), keeping the demo simple while
preserving the extension point.

---

## Data Model — PostgreSQL Schema

`JobDefinition` and `WorkerHealthRecord` become EF entities.
`JobDefinition.Id` becomes a `string` (GUID stored as text, matching the current MongoDB ObjectId pattern).

```sql
CREATE TABLE "JobDefinitions" (
    "Id"                TEXT PRIMARY KEY,
    "JobKey"            TEXT NOT NULL,
    "ArgsJson"          TEXT,
    "ArgsType"          TEXT,
    "Status"            TEXT NOT NULL,
    "RetriesOnFailure"  INTEGER NOT NULL DEFAULT 0,
    "RunAt"             TIMESTAMPTZ,
    "CronPattern"       TEXT,
    "RecurringStartDate" TIMESTAMPTZ,
    "RecurringEndDate"  TIMESTAMPTZ,
    "TriggeredBy"       TEXT,
    "TriggerSource"     TEXT,
    "StartedAt"         TIMESTAMPTZ,
    "CompletedAt"       TIMESTAMPTZ,
    "ErrorMessage"      TEXT,
    "ErrorDetails"      TEXT,
    "ParentId"          TEXT,
    "SchedulingType"    TEXT,
    "CreatedAt"         TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE "WorkerHealthRecords" (
    "WorkerId"              TEXT PRIMARY KEY,
    "IsRunning"             BOOLEAN NOT NULL,
    "LastExecution"         TIMESTAMPTZ,
    "LastMessageReceived"   TIMESTAMPTZ,
    "Timestamp"             TIMESTAMPTZ NOT NULL,
    "ServiceType"           TEXT
);
```

---

## .NET Aspire AppHost

```csharp
// AppHost/Program.cs (sketch)
var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .AddDatabase("asyncjobs");

var rabbitmq = builder.AddRabbitMQ("rabbitmq");

var api = builder.AddProject<Projects.AsyncJobDemo_Api>("api")
    .WithReference(postgres)
    .WithReference(rabbitmq);

var scheduler = builder.AddProject<Projects.AsyncJobDemo_Scheduler>("scheduler")
    .WithReference(postgres)
    .WithReference(rabbitmq);

var worker = builder.AddProject<Projects.AsyncJobDemo_Worker>("worker")
    .WithReference(postgres)
    .WithReference(rabbitmq);

builder.Build().Run();
```

---

## Decisions

| Question | Decision |
|---|---|
| AMQP library | **RabbitMQ.Client** — official minimal client, focused demo |
| Real-time notifications | **HTTP polling only** — no SignalR; `IWorkerHealthNotifier` becomes a no-op |
| Wolverine | **Replaced** — `SubscriptionWorkerBase` uses RabbitMQ.Client consumer; job status writes are direct `IJobRepository` calls in-process |
| `JobDefinition.Id` | **`string`** — `Guid.NewGuid().ToString()`; minimal divergence from MongoDB string IDs |
| API authentication | **None** — open endpoints; auth is orthogonal to the AsyncJob feature |

---

## What Does Not Change

The following are copied verbatim (or near-verbatim) and require only namespace changes:

- `IAsyncJob`, `AsyncJob<TArgs>`, `AsyncJobAttribute`, `NoArgs`
- `JobStatus`, `AsyncJobConstants`, `ScheduleActionType`, `TriggerSources`
- `RecurringOptions`, `JobMetadata`, `IJobMetadataRegistry`, `JobMetadataRegistry`
- `JobArgsValidationException`, `JobArgsValidationError`, `JobException`
- `SubscriptionWorkerBase<T>`, `SubscriptionOptions`, `WorkerState`
- `ISchedulerAction`, `AddSchedulingJobAction`, `UpdateSchedulingJobAction`, `DeleteSchedulingJobAction`
- `ScheduleExecutionJob`, `QuartzJobHelper` — move to `AsyncJobDemo.Quartz` (not Scheduler)
- `AsyncJobsEndpoints` (minus auth decorators)
- `DemoJob` (trivial)

---

---

## Frontend

**Framework:** Angular (standalone app, new project — not embedded in the source application frontend).

### Source

All UI code is copied from `frontend/src/app/admin/jobs/` with targeted modifications.
No other part of the source application frontend is used.

### Components to copy (minimal changes — namespace/import only)

| File | Change |
|---|---|
| `jobs-dashboard.component.ts/.html/.scss` | Remove auth guard, remove SignalR init |
| `job-list.component.ts/.html/.scss` | Copy as-is |
| `worker-health-panel.component.ts/.html/.scss` | Copy as-is |
| `trigger-job-dialog.component.ts/.html/.scss` | Copy as-is |
| `schedule-builder.component.ts/.html/.scss` | Copy as-is |
| `error-detail-dialog.component.ts/.html/.scss` | Copy as-is |
| `admin-jobs.models.ts` | Copy as-is |
| `cron-builder.util.ts` | Copy as-is |

### Files to rewrite / create new

| File | What changes |
|---|---|
| `admin-jobs.service.ts` | Drop SignalR subscriptions; replace with `interval(5000)` polling via `switchMap`. Keep all BehaviorSubjects and HTTP calls. |
| `app.config.ts` | New — minimal `provideHttpClient()`, `provideAnimations()`, `provideRouter()`. No MSAL. |
| `app.component.ts` | New minimal shell — just `<router-outlet>`. |
| `app.routes.ts` | Single route: `''` → `JobsDashboardComponent`. |
| `environment.ts` | Points to API URL injected by Aspire via `__api_base_url__` window var or `VITE_API_URL`. |
| `index.html` | No MSAL script tags. |
| `angular.json` | New project named `async-job-demo`. |
| `package.json` | Angular 20, Angular Material, RxJS only. No MSAL, no SignalR. |

### Dropped dependencies

- `@azure/msal-angular`, `@azure/msal-browser` — no auth
- `@microsoft/signalr` — replaced with polling
- `ngx-toastr` — use Angular Material snackbar
- `ace-builds`, `dexie`, `d3-*`, `showdown` — unrelated features

### Aspire integration

```csharp
var frontend = builder.AddNpmApp("frontend", "../AsyncJobDemo.Frontend")
    .WithReference(api)
    .WithHttpEndpoint(port: 4200, env: "PORT");
```

The Angular dev server proxies `/api/*` to the API service via `proxy.conf.json`.
API base URL is injected through Aspire's environment variable mechanism.

### Polling strategy (replaces SignalR)

```typescript
// In AdminJobsService
private startPolling() {
  interval(5000).pipe(
    switchMap(() => forkJoin([
      this.loadRunningJobs(),
      this.loadCompletedJobs(),
      this.loadFailedJobs(),
      this.loadWorkerHealth(),
    ])),
    takeUntilDestroyed(this.destroyRef)
  ).subscribe();
}
```

---

## Summary of New Code Required

| File / Component | Effort |
|---|---|
| `IJobRepository` + `EfJobRepository` | Medium |
| `IWorkerHealthRepository` + `EfWorkerHealthRepository` | Small |
| `AsyncJobDbContext` + EF migrations | Small |
| `IJobQueue` + `RabbitMqJobQueue` | Medium |
| `IJobScheduler` + `QuartzJobScheduler` | Medium |
| `InMemoryJobScheduler` (for testing) | Small |
| `IJobUserContext` simplification | Trivial |
| `NullWorkerHealthNotifier` | Trivial |
| Revised `SubscriptionWorkerBase` (no Wolverine) | Medium |
| Revised `AsyncJobService` (use `IJobRepository`, `IJobQueue`) | Small |
| Revised `SchedulingJobService` (use `IJobRepository`, `IJobQueue`) | Small |
| Revised `Worker.cs` (direct `IJobRepository` for status) | Small |
| `AsyncJobDemo.AppHost` Aspire program | Small |
| Demo jobs: `CounterJob`, `SlowJob` | Small |
| Service collection extension wiring in each project | Small |
| **Frontend** | |
| `admin-jobs.service.ts` rewrite (polling) | Small |
| New `app.config.ts`, `app.component.ts`, `app.routes.ts` | Trivial |
| Copy + import-fix for 7 components | Small |
| `angular.json`, `package.json`, `proxy.conf.json` | Small |
