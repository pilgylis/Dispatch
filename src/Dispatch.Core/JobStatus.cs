namespace Dispatch.Core;

public static class JobStatus
{
    public const string Queued = "queued";
    public const string ScheduleQueued = "schedule-queued";
    public const string Scheduled = "scheduled";
    public const string Cancelled = "cancelled";
    public const string Running = "running";
    public const string Completed = "completed";
    public const string Failed = "failed";
}
