namespace Dispatch.Core.Models;

public class RecurringOptions
{
    public string? CronPattern { get; set; }
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
}
