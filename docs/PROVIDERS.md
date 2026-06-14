# Custom providers

Dispatch separates infrastructure from business logic through four interfaces in `Dispatch.Core`. You can replace any of them independently without touching the core services, worker processes, or job implementations.

## What is pluggable

| Interface | Default implementation | Concern |
|-----------|----------------------|---------|
| `IJobRepository` | `EfJobRepository` (PostgreSQL) | Job state persistence |
| `IWorkerHealthRepository` | `EfWorkerHealthRepository` (PostgreSQL) | Worker liveness records |
| `IJobQueue` | `RabbitMqJobQueue` | Publishing jobs to a queue |
| `IJobSubscriber` | `RabbitMqJobQueue` | Consuming jobs from a queue |
| `IJobScheduler` | `QuartzJobScheduler` | Scheduling and cron management |

`IJobQueue` and `IJobSubscriber` are always replaced together — the RabbitMQ implementation implements both on the same class, which is the expected pattern for any broker adapter.

---

## Replacing the persistence layer

### Interfaces to implement

**`IJobRepository`** ([src/Dispatch.Core/Abstractions/IJobRepository.cs](../src/Dispatch.Core/Abstractions/IJobRepository.cs))

```csharp
Task<JobDefinition> CreateAsync(JobDefinition job, CancellationToken ct = default);
Task<JobDefinition?> GetByIdAsync(string id, CancellationToken ct = default);
Task UpdateStatusAsync(string id, string status,
    DateTimeOffset? startedAt = null, DateTimeOffset? completedAt = null,
    string? errorMessage = null, string? errorDetails = null,
    CancellationToken ct = default);
Task UpdateSchedulingAsync(string id, string status, CancellationToken ct = default);
Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
Task DeleteAsync(string id, CancellationToken ct = default);
Task<IEnumerable<JobDefinition>> GetActiveJobsAsync(CancellationToken ct = default);
Task<IEnumerable<JobDefinition>> GetByStatusAsync(string status, int limit = 10_000, CancellationToken ct = default);
```

**`IWorkerHealthRepository`** ([src/Dispatch.Core/Abstractions/IWorkerHealthRepository.cs](../src/Dispatch.Core/Abstractions/IWorkerHealthRepository.cs))

```csharp
Task UpsertAsync(WorkerHealthRecord record, CancellationToken ct = default);
Task<IEnumerable<WorkerHealthRecord>> GetAllAsync(CancellationToken ct = default);
```

### Behavioral contracts

**`GetActiveJobsAsync`** is the most important method to get right. It drives scheduler startup and the API's active-jobs endpoint. Return all `JobDefinition` rows whose status is any of `queued`, `schedule-queued`, `scheduled`, or `running`, **and** that are still relevant:

- For one-time jobs: `RunAt` is in the future (or `RunAt` is null).
- For recurring jobs: `CronPattern` is not null, and either `RecurringEndDate` is null or `RecurringEndDate` is in the future.

```csharp
// Approximate filter logic — adapt to your query API
var activeStatuses = new[] { "queued", "schedule-queued", "scheduled", "running" };

return jobs.Where(j =>
    activeStatuses.Contains(j.Status) &&
    (j.CronPattern != null
        ? j.RecurringEndDate == null || j.RecurringEndDate > DateTimeOffset.UtcNow
        : j.RunAt == null || j.RunAt > DateTimeOffset.UtcNow));
```

**`UpdateStatusAsync`** is the hot path — called after every job execution. It only touches status and timing fields; it must not overwrite `JobKey`, `ArgsJson`, or scheduling fields.

**`UpsertAsync`** on `IWorkerHealthRepository` uses `WorkerId` as the natural key. Create a record if it does not exist, update in-place if it does.

### Creating a new project

Follow the same pattern as `Dispatch.EntityFramework`:

```
src/
└── Dispatch.YourProvider/
    ├── Repositories/
    │   ├── YourJobRepository.cs
    │   └── YourWorkerHealthRepository.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
```

Add `Dispatch.Core` as a project reference. No other dependencies from this solution are needed.

### Implementation skeleton

```csharp
// Dispatch.YourProvider/Repositories/YourJobRepository.cs
public class YourJobRepository(IYourDbClient db) : IJobRepository
{
    public async Task<JobDefinition> CreateAsync(JobDefinition job, CancellationToken ct = default)
    {
        job.Id ??= Guid.NewGuid().ToString();
        job.CreatedAt = DateTimeOffset.UtcNow;
        // insert into your store
        await db.InsertAsync(job, ct);
        return job;
    }

    public Task<JobDefinition?> GetByIdAsync(string id, CancellationToken ct = default)
        => db.FindByIdAsync<JobDefinition>(id, ct);

    public async Task UpdateStatusAsync(string id, string status,
        DateTimeOffset? startedAt = null, DateTimeOffset? completedAt = null,
        string? errorMessage = null, string? errorDetails = null,
        CancellationToken ct = default)
    {
        // partial update — only status + timing fields
        await db.PatchAsync(id, new
        {
            Status = status,
            StartedAt = startedAt,
            CompletedAt = completedAt,
            ErrorMessage = errorMessage,
            ErrorDetails = errorDetails
        }, ct);
    }

    public Task UpdateSchedulingAsync(string id, string status, CancellationToken ct = default)
        => db.PatchAsync(id, new { Status = status }, ct);

    public Task UpdateAsync(JobDefinition job, CancellationToken ct = default)
        => db.ReplaceAsync(job, ct);

    public Task DeleteAsync(string id, CancellationToken ct = default)
        => db.DeleteAsync<JobDefinition>(id, ct);

    public Task<IEnumerable<JobDefinition>> GetActiveJobsAsync(CancellationToken ct = default)
    {
        // implement the filter described above
        throw new NotImplementedException();
    }

    public Task<IEnumerable<JobDefinition>> GetByStatusAsync(string status, int limit = 10_000, CancellationToken ct = default)
        => db.QueryAsync<JobDefinition>(j => j.Status == status, limit, ct);
}
```

### Registration extension

Persistence providers extend `IDispatchPersistenceBuilder` (from `Dispatch.Core.Builders`), not `IServiceCollection` directly. This lets them compose naturally inside `AddDispatchCore(cfg => ...)`.

```csharp
// Dispatch.YourProvider/Extensions/ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IDispatchPersistenceBuilder UseYourProvider(
        this IDispatchPersistenceBuilder builder,
        string connectionString)
    {
        // register your db client / context
        builder.Services.AddSingleton<IYourDbClient>(_ => new YourDbClient(connectionString));

        builder.Services.AddScoped<IJobRepository, YourJobRepository>();
        builder.Services.AddScoped<IWorkerHealthRepository, YourWorkerHealthRepository>();
        return builder;
    }
}
```

### Wiring it up

In `Dispatch.Api`, `Dispatch.Scheduler`, and `Dispatch.Worker`, replace the existing `.UseNpgsql(...)` call inside `AddDispatchCore`:

```csharp
// Before
services.AddDispatchCore(cfg =>
    cfg.AddPersistence().UseNpgsql(connectionString));

// After
services.AddDispatchCore(cfg =>
    cfg.AddPersistence().UseYourProvider(connectionString));
```

All three processes share the same persistence interface — swap it in all three.

---

## Replacing the message broker

### Interfaces to implement

**`IJobQueue`** ([src/Dispatch.Core/Abstractions/IJobQueue.cs](../src/Dispatch.Core/Abstractions/IJobQueue.cs))

```csharp
Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default);
```

**`IJobSubscriber`** ([src/Dispatch.Core/Abstractions/IJobSubscriber.cs](../src/Dispatch.Core/Abstractions/IJobSubscriber.cs))

```csharp
IDisposable Subscribe(string queueName, Func<string, Task> handler);
```

### Behavioral contracts

**Queue names** are passed at call time, not baked into configuration. The system uses three named queues:

| Constant | Value | Used for |
|----------|-------|---------|
| `DispatchConstants.WorkerQueue` | `"worker"` | Immediate job execution |
| `DispatchConstants.WorkerSingletonQueue` | `"workersingle"` | Singleton (at-most-once) jobs |
| `DispatchConstants.SchedulerQueue` | `"scheduler"` | Schedule create/update/delete commands |

**`PublishAsync`** serializes `JobDefinition` to JSON and sends it to the named queue. Messages must be durable — they must survive a broker restart.

**`Subscribe`** starts consuming the named queue and invokes the handler with the raw JSON string for each message. The returned `IDisposable` cancels the subscription when disposed.

Delivery semantics required:
- **At-least-once**: requeue or retry messages whose handler throws.
- **Prefetch 1**: deliver one message per consumer at a time so work is distributed fairly across worker instances.
- **Manual acknowledgment**: acknowledge only after the handler returns without throwing.

The handler always receives a JSON-serialized `JobDefinition`. Serialization is handled inside `PublishAsync`; deserialization is handled by the consuming worker before calling job business logic.

### Creating a new project

```
src/
└── Dispatch.YourBroker/
    ├── YourBrokerQueue.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
```

### Implementation skeleton

The RabbitMQ adapter implements both interfaces on the same class; follow that pattern:

```csharp
public class YourBrokerQueue : IJobQueue, IJobSubscriber, IDisposable
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IYourBrokerClient _client;

    public YourBrokerQueue(IYourBrokerClient client)
    {
        _client = client;
    }

    public async Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(job, _json);
        await _client.SendAsync(queueName, json, persistent: true, ct);
    }

    public IDisposable Subscribe(string queueName, Func<string, Task> handler)
    {
        // Start consuming queueName.
        // On each message:
        //   - call await handler(messageBody)
        //   - ack on success
        //   - requeue / nack on exception (do not ack)
        // Respect prefetch = 1.
        return _client.StartConsumer(queueName, async (body, ack, nack) =>
        {
            try
            {
                await handler(body);
                await ack();
            }
            catch
            {
                await nack(requeue: true);
            }
        });
    }

    public void Dispose() => _client.Dispose();
}
```

### Registration extension

Broker providers extend `IDispatchMessagingBuilder` (from `Dispatch.Core.Builders`).

```csharp
// Dispatch.YourBroker/Extensions/ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IDispatchMessagingBuilder UseYourBroker(
        this IDispatchMessagingBuilder builder,
        string connectionString)
    {
        builder.Services.Configure<YourBrokerOptions>(o => o.ConnectionString = connectionString);

        // Single instance shared between publisher and subscriber
        builder.Services.AddSingleton<YourBrokerQueue>();
        builder.Services.AddSingleton<IJobQueue>(sp => sp.GetRequiredService<YourBrokerQueue>());
        builder.Services.AddSingleton<IJobSubscriber>(sp => sp.GetRequiredService<YourBrokerQueue>());
        return builder;
    }
}
```

### Wiring it up

Replace `.UseRabbitMq(...)` inside `AddDispatchCore` in `Dispatch.Api`, `Dispatch.Scheduler`, and `Dispatch.Worker`:

```csharp
// Before
services.AddDispatchCore(cfg =>
    cfg.AddMessaging().UseRabbitMq(connectionString));

// After
services.AddDispatchCore(cfg =>
    cfg.AddMessaging().UseYourBroker(connectionString));
```

The `Api` process only publishes (`IJobQueue`). The `Worker` and `Scheduler` processes subscribe (`IJobSubscriber`) and may also publish (when the scheduler enqueues child executions). Register in all three.

---

## Replacing the scheduler

### Interface to implement

**`IJobScheduler`** ([src/Dispatch.Core/Abstractions/IJobScheduler.cs](../src/Dispatch.Core/Abstractions/IJobScheduler.cs))

```csharp
Task ScheduleAsync(JobDefinition job, CancellationToken ct = default);
Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
Task DeleteAsync(string jobId, CancellationToken ct = default);
Task LoadActiveJobsAsync(CancellationToken ct = default);
```

### Behavioral contracts

**`LoadActiveJobsAsync`** is called once when `Dispatch.Scheduler` starts. It reads active jobs from `IJobRepository.GetActiveJobsAsync()` and re-registers each one with the underlying scheduling engine. This compensates for in-memory schedulers that lose state on restart.

**`ScheduleAsync`** inspects the `JobDefinition` to determine what kind of trigger to create:

```csharp
if (job.CronPattern != null)
    // recurring — create a cron trigger from job.CronPattern
    // honour job.RecurringStartDate and job.RecurringEndDate as bounds
else
    // one-time — fire once at job.RunAt
```

At each fire time, the scheduler must:
1. Fetch the `JobDefinition` from `IJobRepository` by the stored ID.
2. Verify its status is still `scheduled` (the job may have been cancelled).
3. Call `IJobDispatcher.DispatchScheduledAsync(job)` to create a child execution and enqueue it to the worker.
4. Update the parent job's status to `scheduled` (it stays registered for recurring) or `completed` (for one-time).

**`UpdateAsync`** replaces an existing trigger — delete the old trigger by `job.Id`, then call `ScheduleAsync` with the updated `JobDefinition`.

**`DeleteAsync`** removes the trigger and updates the job status to `cancelled` in the database. Must not throw if no trigger exists for the given ID (idempotent).

### Dependencies available in `Dispatch.Scheduler`

Your implementation can inject any registered service. The services you will need are already registered when `AddDispatchCore()` is called:

```csharp
IJobRepository        // read active jobs and update status
IJobDispatcher        // enqueue child executions at fire time
```

### Creating a new project

```
src/
└── Dispatch.YourScheduler/
    ├── YourJobScheduler.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
```

### Implementation skeleton

```csharp
public class YourJobScheduler(
    IJobRepository repository,
    IJobDispatcher dispatcher,
    ILogger<YourJobScheduler> logger) : IJobScheduler
{
    public async Task LoadActiveJobsAsync(CancellationToken ct = default)
    {
        var active = await repository.GetActiveJobsAsync(ct);
        foreach (var job in active.Where(j => j.Status == JobStatus.Scheduled))
            await ScheduleAsync(job, ct);
    }

    public async Task ScheduleAsync(JobDefinition job, CancellationToken ct = default)
    {
        if (job.CronPattern != null)
            RegisterCron(job);         // repeat until RecurringEndDate
        else if (job.RunAt.HasValue)
            RegisterOneShot(job);      // fire at job.RunAt

        await repository.UpdateSchedulingAsync(job.Id, JobStatus.Scheduled, ct);
    }

    public async Task UpdateAsync(JobDefinition job, CancellationToken ct = default)
    {
        await DeleteAsync(job.Id, ct);
        await ScheduleAsync(job, ct);
    }

    public Task DeleteAsync(string jobId, CancellationToken ct = default)
    {
        Unregister(jobId);             // no-op if not registered
        return Task.CompletedTask;
    }

    // Called by your scheduler engine at each trigger fire
    private async Task OnFireAsync(string jobId)
    {
        var job = await repository.GetByIdAsync(jobId);
        if (job?.Status != JobStatus.Scheduled) return;

        await dispatcher.DispatchScheduledAsync(job);
    }

    private void RegisterCron(JobDefinition job) { /* engine-specific */ }
    private void RegisterOneShot(JobDefinition job) { /* engine-specific */ }
    private void Unregister(string jobId) { /* engine-specific */ }
}
```

### Registration extension

The scheduler registers directly on `IServiceCollection` — unlike persistence and messaging it has no builder wrapper, since only `Dispatch.Scheduler` consumes it.

```csharp
// Dispatch.YourScheduler/Extensions/ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddYourJobScheduler(this IServiceCollection services)
    {
        // register your underlying scheduling engine here
        services.AddSingleton<IJobScheduler, YourJobScheduler>();
        return services;
    }
}
```

### Wiring it up

The scheduler interface is only used in `Dispatch.Scheduler`. Replace the existing call there:

```csharp
// Before
services.AddQuartzJobScheduler();

// After
services.AddYourJobScheduler();
```

---

## Combining providers

All three areas are independent. Any combination is valid:

```csharp
// Example: keep PostgreSQL, swap to Azure Service Bus, swap to Hangfire
services.AddDispatchCore(cfg =>
{
    cfg.AddPersistence().UseNpgsql(pgConnectionString);
    cfg.AddMessaging().UseAzureServiceBus(sbConnectionString);
});
services.AddHangfireJobScheduler();
```

The only constraint is that every host that touches a given interface must register the same provider. `IJobRepository` and the message broker are used by all three hosts (Api, Worker, Scheduler). `IJobScheduler` is only used by `Dispatch.Scheduler`.
