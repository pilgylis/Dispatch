# Dispatch

A reference implementation of a **distributed background job system** for .NET — built to show how to separate job enqueueing, execution, and scheduling into independent processes connected by a message bus.

## Who this is for

This repo is for .NET developers building (or evaluating) a background job system where:

- Job execution must be **isolated from the web process** — for CPU/memory-intensive work like report generation, file processing, or AI inference
- Every job needs a **status lifecycle** visible to callers (`queued → running → completed/failed`), not just fire-and-forget
- Scheduling should be **managed at runtime** via an API — create, modify, and cancel recurring jobs without redeploying
- You want an [.NET Aspire](https://learn.microsoft.com/en-us/dotnet/aspire/get-started/aspire-overview)-native approach with pluggable infrastructure

If Hangfire works for your use case, use Hangfire. Dispatch is for when the executor must live in a separate process from the web tier.

## What you will find here

| Area | Where to look |
|------|---------------|
| Core abstractions (`IJobDispatcher`, `IJobScheduleService`, `IJobRepository`, `IJobQueue`) | [Dispatch.Core](src/Dispatch.Core/) |
| Infrastructure implementations (EF Core + PostgreSQL, Quartz.NET, and a RabbitMQ message bus adapter) | [Dispatch.EntityFramework](src/Dispatch.EntityFramework/), [Dispatch.RabbitMq](src/Dispatch.RabbitMq/), [Dispatch.QuartzProvider](src/Dispatch.QuartzProvider/) |
| Runnable end-to-end demo | Three .NET processes + Angular frontend, wired via .NET Aspire |
| Angular dashboard | Job status visibility, worker health panel, trigger dialog, schedule builder |

## How to read this repo

1. [Architecture](docs/ARCHITECTURE.md) — process boundaries, data flow, and how the abstractions fit together
2. [Getting started](docs/GETTING_STARTED.md) — prerequisites, run the stack locally, define and dispatch your first job
3. [API reference](docs/API.md) — REST endpoints and how to integrate from a client
4. [Custom providers](docs/PROVIDERS.md) — replace the persistence layer, message broker, or scheduler with your own implementation

## License

MIT — see [LICENSE](LICENSE).
