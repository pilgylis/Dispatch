namespace Dispatch.Api.Features.Jobs;

public record JobExecutionDto(
    string JobId,
    string JobKey,
    string Status,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? ErrorMessage,
    string? ErrorDetails,
    string? TriggeredBy,
    string? TriggerSource);

public record WorkerHealthDto(
    string WorkerId,
    bool IsRunning,
    DateTime? LastExecution,
    DateTime? LastMessageReceived,
    DateTime Timestamp,
    string? ServiceType);

public record CreateJobRequest(string JobKey, string? ArgsJson = null, int RetriesOnFailure = 0);
public record CreateScheduledJobRequest(string JobKey, DateTimeOffset ScheduledAt, string? ArgsJson = null);
public record CreateRecurringJobRequest(string JobKey, string CronExpression, string? ArgsJson = null);
