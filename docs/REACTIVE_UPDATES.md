# Reactive Updates with SignalR

The current dashboard uses HTTP polling to track job and worker status. This document describes the limitations of that approach and how to replace it with a SignalR push model.

## Current Architecture

The Angular frontend polls four endpoints every 5 seconds via `AdminJobsService`:

```
GET /api/jobs/executions?status=running
GET /api/jobs/executions?status=completed
GET /api/jobs/executions?status=failed
GET /api/jobs/workers
```

A separate `interval(1000)` in `JobListComponent` recalculates elapsed time on the client side.

**Problems with polling:**
- 4 HTTP requests every 5 seconds per connected browser tab, regardless of whether anything changed
- Status transitions (queued → running → completed) are only visible after the next poll cycle — up to 5 seconds late
- Workers write health ticks to the database every 10 seconds; the frontend may read stale data
- The system cannot distinguish "nothing changed" from "the server is slow"

---

## Proposed Architecture: SignalR Hub

Replace polling with a SignalR hub. The API pushes events to connected clients the moment a job status changes or a worker health record is updated. The frontend subscribes once and reacts.

```
Worker/Scheduler
     │
     ▼ status change
IJobEventPublisher ──► SignalR Hub ──► Browser (Angular)
                               │
                               └──► Worker health ticks
```

### Events to Push

| Event | Trigger | Payload |
|---|---|---|
| `JobStatusChanged` | Worker updates job status | `{ jobId, status, startedAt, completedAt, errorMessage }` |
| `WorkerHealthUpdated` | Worker health tick | `{ workerId, isRunning, lastExecution, lastMessageReceived }` |

---

## Backend Implementation

### 1. Add the SignalR Hub

```csharp
// src/Dispatch.Api/Hubs/DispatchHub.cs
public class DispatchHub : Hub
{
    // Clients connect here; no server-invokable methods needed initially
}
```

Register it in `Program.cs`:

```csharp
builder.Services.AddSignalR();

app.MapHub<DispatchHub>("/hubs/dispatch");
```

Add the NuGet package if targeting Azure SignalR Service later:

```xml
<PackageReference Include="Microsoft.AspNetCore.SignalR" Version="..." />
```

SignalR is included in the ASP.NET Core shared framework — no extra package is needed for self-hosted.

### 2. Publish Job Events from the Worker

Inject `IHubContext<DispatchHub>` wherever job status is updated. In `Dispatch.Worker`, the status transitions happen in `Worker.cs`. Introduce a thin abstraction so the worker project does not take a hard dependency on the hub:

```csharp
// src/Dispatch.Core/Events/IJobEventPublisher.cs
public interface IJobEventPublisher
{
    Task PublishJobStatusChangedAsync(JobDefinition job, CancellationToken ct = default);
    Task PublishWorkerHealthUpdatedAsync(WorkerHealthRecord record, CancellationToken ct = default);
}
```

Implement it in `Dispatch.Api` (or a shared infrastructure project) using the hub context:

```csharp
// src/Dispatch.Api/Events/SignalRJobEventPublisher.cs
public class SignalRJobEventPublisher(IHubContext<DispatchHub> hub) : IJobEventPublisher
{
    public Task PublishJobStatusChangedAsync(JobDefinition job, CancellationToken ct = default) =>
        hub.Clients.All.SendAsync("JobStatusChanged", new
        {
            job.Id,
            job.Status,
            job.StartedAt,
            job.CompletedAt,
            job.ErrorMessage,
        }, ct);

    public Task PublishWorkerHealthUpdatedAsync(WorkerHealthRecord record, CancellationToken ct = default) =>
        hub.Clients.All.SendAsync("WorkerHealthUpdated", new
        {
            record.WorkerId,
            record.IsRunning,
            record.LastExecution,
            record.LastMessageReceived,
        }, ct);
}
```

Register it:

```csharp
builder.Services.AddScoped<IJobEventPublisher, SignalRJobEventPublisher>();
```

Call it after each repository write in `Worker.cs`:

```csharp
await _repository.UpdateStatusAsync(job);
await _eventPublisher.PublishJobStatusChangedAsync(job, ct);
```

And in `WorkerHealthTickHandler`:

```csharp
await _healthRepository.UpsertAsync(record);
await _eventPublisher.PublishWorkerHealthUpdatedAsync(record, ct);
```

> **Worker/Scheduler isolation:** `Dispatch.Worker` and `Dispatch.Scheduler` do not host the SignalR hub — they cannot call `IHubContext` directly. Route events through one of:
> - **Option A (simple):** Both services call the Dispatch API over HTTP to trigger a push (adds latency, adds an HTTP hop).
> - **Option B (preferred):** Publish events to a lightweight in-process event bus or a dedicated RabbitMQ exchange. The API subscribes and fans out via SignalR. This keeps worker/scheduler decoupled from the API.

The Option B flow:

```
Worker ──► RabbitMQ (dispatch.events exchange)
                │
                ▼
          API background consumer
                │
                ▼
         IHubContext<DispatchHub>
                │
                ▼
          Browser clients
```

### 3. CORS for SignalR

If the Angular dev server runs on a different port, add the SignalR origin to your CORS policy:

```csharp
builder.Services.AddCors(opts =>
    opts.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials())); // required for SignalR
```

---

## Frontend Implementation

### 1. Install the SignalR Client

```bash
npm install @microsoft/signalr
```

### 2. Replace Polling in `AdminJobsService`

```typescript
import * as signalR from '@microsoft/signalr';

@Injectable({ providedIn: 'root' })
export class AdminJobsService {
  private hub: signalR.HubConnection;

  readonly runningJobs$   = new BehaviorSubject<JobExecution[]>([]);
  readonly completedJobs$ = new BehaviorSubject<JobExecution[]>([]);
  readonly failedJobs$    = new BehaviorSubject<JobExecution[]>([]);
  readonly workerHealth$  = new BehaviorSubject<WorkerHealth[]>([]);

  constructor(private http: HttpClient) {
    this.hub = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/dispatch')
      .withAutomaticReconnect()
      .build();
  }

  async init(): Promise<void> {
    // Load initial state once on connect
    await this.refreshAll();

    this.hub.on('JobStatusChanged', (job: JobExecution) => {
      this.applyJobUpdate(job);
    });

    this.hub.on('WorkerHealthUpdated', (record: WorkerHealth) => {
      const current = this.workerHealth$.value;
      const updated = current.map(w => w.workerId === record.workerId ? record : w);
      if (!updated.some(w => w.workerId === record.workerId)) updated.push(record);
      this.workerHealth$.next(updated);
    });

    await this.hub.start();
  }

  private async refreshAll(): Promise<void> {
    const [running, completed, failed, workers] = await Promise.all([
      this.http.get<JobExecution[]>('/api/jobs/executions?status=running').toPromise(),
      this.http.get<JobExecution[]>('/api/jobs/executions?status=completed').toPromise(),
      this.http.get<JobExecution[]>('/api/jobs/executions?status=failed').toPromise(),
      this.http.get<WorkerHealth[]>('/api/jobs/workers').toPromise(),
    ]);
    this.runningJobs$.next(running ?? []);
    this.completedJobs$.next(completed ?? []);
    this.failedJobs$.next(failed ?? []);
    this.workerHealth$.next(workers ?? []);
  }

  private applyJobUpdate(job: JobExecution): void {
    // Remove from all lists first, then add to the correct one
    const remove = (list$: BehaviorSubject<JobExecution[]>) =>
      list$.next(list$.value.filter(j => j.id !== job.id));

    remove(this.runningJobs$);
    remove(this.completedJobs$);
    remove(this.failedJobs$);

    if (job.status === 'running')   this.runningJobs$.next([job, ...this.runningJobs$.value]);
    if (job.status === 'completed') this.completedJobs$.next([job, ...this.completedJobs$.value]);
    if (job.status === 'failed')    this.failedJobs$.next([job, ...this.failedJobs$.value]);
  }

  destroy(): void {
    this.hub.stop();
  }
}
```

The elapsed-time interval in `JobListComponent` (`interval(1000)`) is a pure client-side display concern and is unaffected by this change.

### 3. Connection State Indicator (optional)

Expose the hub's connection state so the UI can show a "Reconnecting…" banner:

```typescript
readonly connectionState$ = new BehaviorSubject<signalR.HubConnectionState>(
  signalR.HubConnectionState.Disconnected
);

// Inside init():
this.hub.onreconnecting(() =>
  this.connectionState$.next(signalR.HubConnectionState.Reconnecting));
this.hub.onreconnected(() =>
  this.connectionState$.next(signalR.HubConnectionState.Connected));
this.hub.onclose(() =>
  this.connectionState$.next(signalR.HubConnectionState.Disconnected));
```

---

## Scoped Push (optional optimisation)

Broadcasting to `Clients.All` works for small deployments. For larger ones, push only to clients that care:

```csharp
// Push only to clients watching a specific job
await hub.Clients.Group($"job:{job.Id}").SendAsync("JobStatusChanged", payload, ct);

// Client joins the group when it navigates to a job detail page
await hub.Groups.AddToGroupAsync(Context.ConnectionId, $"job:{jobId}");
```

---

## Scaling Across Multiple API Instances

A single API instance holds all active SignalR connections. When the API runs behind a load balancer with multiple replicas, a push originating from replica A will not reach clients connected to replica B.

Fix with a SignalR backplane. The simplest option given the existing RabbitMQ dependency is the **Azure SignalR Service** (managed) or a **Redis backplane**:

```csharp
// Redis backplane
builder.Services.AddSignalR().AddStackExchangeRedis("redis-connection-string");

// Azure SignalR Service
builder.Services.AddSignalR().AddAzureSignalR("connection-string");
```

If neither is available, a RabbitMQ fanout exchange between API replicas can serve the same role, though it requires manual implementation.

---

## Migration Strategy

1. Add the SignalR hub and wire up event publishing without removing the polling endpoints.
2. Ship the Angular changes behind a feature flag — clients fall back to polling if the hub is unavailable.
3. Validate that all status transitions are visible in real time via the hub.
4. Remove the `interval(5000)` polling once confidence is high.
5. Retain the REST endpoints (`/api/jobs/executions`, `/api/jobs/workers`) for initial page load and for external integrations.
