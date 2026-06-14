# Architecture

## Process boundaries

Dispatch runs as three separate processes. Each has a single responsibility and communicates through RabbitMQ queues and a shared PostgreSQL database.

```
┌─────────────────────────────────────────┐
│  Dispatch.Api  (REST)                   │
│    POST /api/jobs          → immediate  │
│    POST /api/jobs/scheduled → one-time  │
│    POST /api/jobs/recurring → cron      │
└───────────────────┬─────────────────────┘
                    │ RabbitMQ "worker" queue
          ┌─────────┴──────────┐
          ▼                    ▼
┌──────────────────┐  ┌────────────────────────────────────┐
│ Dispatch.Worker  │  │ Dispatch.Scheduler                 │
│ Executes jobs    │  │ Manages Quartz triggers             │
│ Updates status   │  │ At fire time → publishes to Worker  │
└────────┬─────────┘  └────────────────────────────────────┘
         │
         ▼ (direct call)
┌──────────────────────────────┐
│ PostgreSQL (via EF Core)     │
│  JobDefinitions              │
│  WorkerHealthRecords         │
└──────────────────────────────┘
```

The **API** receives job requests and writes a `JobDefinition` row, then publishes the job ID to the appropriate RabbitMQ queue.

The **Worker** consumes the queue, resolves the job handler from DI, executes it, and updates the `JobDefinition` status directly via `IJobRepository` — no inter-process messaging for status updates.

The **Scheduler** loads active scheduled/recurring jobs from the database on startup, registers them with Quartz.NET, and at each fire time publishes to the worker queue. It also listens on a separate queue for schedule create/update/delete commands from the API.

## Project structure

```
src/
├── Dispatch.Core/               ← Abstractions, models, core services (no infra deps)
├── Dispatch.BackgroundJobBase/  ← Base classes for RabbitMQ-backed worker processes
├── Dispatch.EntityFramework/    ← EF Core + PostgreSQL repositories
├── Dispatch.RabbitMq/           ← IJobQueue / IJobSubscriber implementations
├── Dispatch.QuartzProvider/             ← IJobScheduler implementation (Quartz.NET)
├── Dispatch.Jobs/               ← Demo job implementations
├── Dispatch.Api/                ← REST API (minimal API, no auth)
├── Dispatch.Scheduler/          ← Quartz-backed scheduler process
├── Dispatch.Worker/             ← Job executor process
└── Dispatch.AppHost/            ← .NET Aspire orchestration entry point
frontend/                        ← Angular 20 dashboard (polling, Angular Material)
```

## Dependency graph

`Dispatch.Core` has no infrastructure dependencies. Every other project depends on it, and infrastructure packages implement its interfaces.

```
Dispatch.Core
    ← Dispatch.BackgroundJobBase
    ← Dispatch.EntityFramework
    ← Dispatch.RabbitMq
    ← Dispatch.QuartzProvider
    ← Dispatch.Jobs
    ← Dispatch.Api
    ← Dispatch.Scheduler
    ← Dispatch.Worker
```

## Key abstractions

`Dispatch.Core` exposes only interfaces. Infrastructure packages implement them and can be swapped independently:

| Interface | Default implementation | Notes |
|-----------|----------------------|-------|
| `IJobRepository` | `EfJobRepository` (PostgreSQL) | Pluggable — any EF-compatible provider |
| `IJobQueue` | `RabbitMqJobQueue` | Publish side — writes to a named queue |
| `IJobSubscriber` | `RabbitMqJobQueue` | Subscribe side — consumes a named queue |
| `IJobScheduler` | `QuartzJobScheduler` | `InMemoryJobScheduler` available for tests |
| `IJobUserContext` | Returns `null` (system trigger) | Override with `HttpContextJobUserContext` in API |
| `IWorkerHealthNotifier` | `NullWorkerHealthNotifier` | Plug in SignalR, webhooks, etc. if needed |
