# Getting started

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [.NET Aspire workload](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling): `dotnet workload install aspire`
- [Node.js 20+](https://nodejs.org/) — for the Angular dashboard
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) — Aspire provisions PostgreSQL and RabbitMQ containers automatically

## Run the stack

```bash
git clone https://github.com/your-username/dispatch.git
cd dispatch

# Install Angular dependencies
cd frontend && npm install && cd ..

# Start everything: API + Worker + Scheduler + Angular + PostgreSQL + RabbitMQ
dotnet run --project src/Dispatch.AppHost
```

The Aspire dashboard URL is printed in the console. The Angular dashboard is available on port 4200.

## Verify it works

Once the stack is running, fire a demo job:

```http
POST http://localhost:<api-port>/api/jobs
Content-Type: application/json

{ "jobKey": "demo-job" }
```

The response returns a job ID. Open the Angular dashboard and you will see the job move from `queued` → `running` → `completed` as the Worker processes it.

## Defining a job

Reference `Dispatch.Core`, implement `IAsyncJob<TArgs>`, and decorate with `[AsyncJob]`:

```csharp
[AsyncJob("generate-report")]
public class GenerateReportJob : AsyncJob<ReportArgs>
{
    protected override async Task ExecuteAsync(ReportArgs args, CancellationToken ct)
    {
        // runs in Dispatch.Worker, isolated from the web process
    }
}

public record ReportArgs(string ReportId, string Format);
```

Register the job in `Dispatch.Worker`'s DI setup:

```csharp
services.AddScoped<GenerateReportJob>();
```

## Dispatching jobs

Inject `IJobDispatcher` for immediate execution or `IJobScheduleService` for scheduled and recurring jobs:

```csharp
// Immediate execution
await dispatcher.DispatchAsync("generate-report", new ReportArgs("rpt-1", "pdf"));

// One-time scheduled
await scheduleService.CreateOneTimeAsync(
    DateTimeOffset.UtcNow.AddHours(2),
    "generate-report",
    new ReportArgs("rpt-2", "csv"));

// Recurring (cron)
await scheduleService.CreateRecurringAsync(
    new RecurringOptions { CronPattern = "0 2 * * *" },   // daily at 02:00 UTC
    "generate-report",
    new ReportArgs("rpt-3", "pdf"));
```

## Demo jobs

`Dispatch.Jobs` contains three jobs for exercising the stack:

| Job key | What it does |
|---------|--------------|
| `demo-job` | Logs a message and completes immediately |
| `counter-job` | Iterates N times with a configurable delay between steps |
| `slow-job` | Sleeps for a configurable duration then completes |

Trigger any of them from the Angular dashboard's trigger dialog without writing code.
