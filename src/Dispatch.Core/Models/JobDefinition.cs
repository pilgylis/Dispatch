namespace Dispatch.Core.Models;

public class JobDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? JobKey { get; set; }
    public string? ArgsJson { get; set; }
    public string? ArgsType { get; set; }
    public string? TriggeredBy { get; set; }
    public string? TriggerSource { get; set; }
    public int RetriesOnFailure { get; set; } = 3;
    public DateTimeOffset? RunAt { get; set; }
    public DateTimeOffset? RecurringStartDate { get; set; }
    public DateTimeOffset? RecurringEndDate { get; set; }
    public string? CronPattern { get; set; }
    public string? Status { get; set; }
    public string? ParentId { get; set; }
    public string? SchedulingType { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorDetails { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
