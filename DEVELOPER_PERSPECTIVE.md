# Dispatch Library — Developer Perspective Analysis

## First Impression: "Do I need another job scheduler?"

The honest first reaction is skepticism. The .NET ecosystem already has Hangfire, Quartz, MassTransit sagas, and even Wolverine. A developer's first question is: **why does this exist?**

The answer becomes clear once they see the architecture — this isn't just a job scheduler. It's a **distributed job execution system** where the enqueuer (API), executor (Worker), and scheduler (Quartz) are *separate processes communicating via RabbitMQ*. That's fundamentally different from Hangfire, which assumes the scheduler and executor live in the same process and share a database.

---

## What a Developer Would Expect

**From the `IJob` / `[Job]` contract:**
```csharp
[Job("my-report")]
public class GenerateReportJob : Job<ReportArgs>
{
    protected override async Task ExecuteAsync(ReportArgs args, CancellationToken ct) { ... }
}
```
They'd expect: *implement the base class, decorate with `[Job]`, and the system handles everything else.* No manual queue binding, no infrastructure plumbing in the job itself. This is the core promise and it's clean.

**From the REST API:**
```
POST /api/jobs              → fire-and-forget immediately
POST /api/jobs/scheduled    → run at a specific time
POST /api/jobs/recurring    → cron expression
```
They'd expect a clean contract with a job key and typed args — and they'd want the dashboard URL to verify it worked.

**From the dashboard:** Status visibility — is the job queued, running, failed, completed? Worker health — are my workers alive? Error details — what went wrong and where?

---

## Problems It Solves Specifically

**1. Offloading work from HTTP request handlers** — the most universal use case. A user uploads a file → API dispatches a `ProcessFileJob` → response returns immediately → Worker executes it in the background. No blocking, no timeouts.

**2. Cross-process isolation** — the Worker can crash without taking the API down. This matters for CPU/memory-intensive operations (PDF generation, video transcoding, large data exports) where you want them physically separated from the web tier.

**3. Scheduled execution without a cron daemon** — no OS-level cron jobs, no Azure Logic Apps, no separate orchestration service. Schedule it from code, see it in the dashboard, cancel it via API.

**4. Recurring jobs with a GUI** — not `AddHostedService<>` that you restart to reconfigure. A developer can create a recurring job via REST, see its next fire time, modify or delete it, all without a redeploy.

**5. Worker health monitoring** — knowing *which workers are alive and when they last processed a message* is infrastructure visibility you'd otherwise build yourself from scratch.

---

## Use Cases Where This Fits Best

| Scenario | Why it fits |
|---|---|
| **Report generation** (async, user-triggered) | Jobs dispatched on demand, user sees "processing" status via polling, downloads result when complete |
| **Data import/export pipelines** | Long-running, potentially retried on failure, needs isolation from the web process |
| **Nightly/recurring data sync** | Cron-based recurring jobs, Quartz handles the scheduling, visible in dashboard |
| **AI processing tasks** (embeddings, classification, OCR) | Expensive, queued, rate-limited via worker concurrency |
| **Email / notification dispatch** | Fire-and-forget from API, not the user's problem if it takes 10 seconds |
| **Multi-tenant SaaS background work** | Each job carries `TriggeredBy`/`TriggerSource` — built-in audit trail |
| **Dev teams already on RabbitMQ + .NET Aspire** | Zero new infrastructure, drops in as a first-class Aspire participant |

---

## Where a Developer Would Hesitate

- **"My app uses Redis streams / Azure Service Bus / SQS"** — `IJobQueue` is the right abstraction, but they'd need to write their own implementation. The library only ships a RabbitMQ one.
- **"I need job retry with backoff"** — the `RetriesOnFailure` field exists on the model, but they'd want to know if the Worker handles this automatically or if it needs to be wired up.
- **"I'm already on Hangfire"** — migration cost is real; Dispatch only wins if they need the cross-process isolation or RabbitMQ-native routing.
- **"I don't want to run a separate Worker process locally"** — Aspire helps a lot here, but it's still more moving parts than `app.UseHangfireServer()`.

---

## The Core Value Proposition in One Sentence

Dispatch is for .NET developers who need **typed, distributed background job execution with built-in scheduling, status tracking, and a dashboard** — and whose infrastructure is already RabbitMQ-based or Aspire-native — where the separation of the executor from the web process is a hard requirement, not an afterthought.
