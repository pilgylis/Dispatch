# API reference

The API runs with no authentication — endpoints are open for demo purposes. All paths are prefixed with `/api`.

## Endpoints

### Jobs

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/api/jobs` | List all registered job types and their argument schemas |
| `POST` | `/api/jobs` | Enqueue a job for immediate execution |
| `GET` | `/api/jobs/executions` | Query job history; filter by `?status=` (`queued`, `running`, `completed`, `failed`) |
| `GET` | `/api/jobs/workers` | Worker health records — which workers are alive and when they last processed a message |

### Scheduling

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/api/jobs/scheduled` | Create a one-time scheduled job |
| `POST` | `/api/jobs/recurring` | Create a recurring cron job |
| `PUT` | `/api/jobs/scheduled/{id}` | Update the run time or retry policy of a one-time job |
| `PUT` | `/api/jobs/recurring/{id}` | Update the cron pattern or retry policy of a recurring job |
| `DELETE` | `/api/jobs/{id}` | Delete a scheduled or recurring job and cancel future executions |

## Request bodies

### `POST /api/jobs` — fire and forget

```json
{
  "jobKey": "generate-report",
  "argsJson": "{\"reportId\":\"rpt-1\",\"format\":\"pdf\"}",
  "retriesOnFailure": 0
}
```

### `POST /api/jobs/scheduled` — one-time

```json
{
  "runAt": "2026-07-01T02:00:00Z",
  "jobKey": "generate-report",
  "argsJson": "{\"reportId\":\"rpt-2\",\"format\":\"csv\"}",
  "retriesOnFailure": 0
}
```

### `POST /api/jobs/recurring` — cron

```json
{
  "cronPattern": "0 2 * * *",
  "startDate": "2026-07-01T00:00:00Z",
  "endDate": null,
  "jobKey": "generate-report",
  "argsJson": "{\"reportId\":\"rpt-3\",\"format\":\"pdf\"}",
  "retriesOnFailure": 0
}
```

## Dashboard

The Angular frontend (port 4200) provides a UI over these same endpoints:

- **Job list** — running, completed, and failed executions with error details and stack traces
- **Worker health panel** — which worker instances are alive and their last heartbeat
- **Trigger dialog** — fire any registered job type with typed arguments, without writing code
- **Schedule builder** — create one-time or recurring jobs with a cron expression editor; polls every 5 seconds for status updates
