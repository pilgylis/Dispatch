namespace Dispatch.Core.Models;

public class WorkerHealthRecord
{
    public string WorkerId { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public DateTime? LastExecution { get; set; }
    public DateTime? LastMessageReceived { get; set; }
    public DateTime Timestamp { get; set; }
    public string? ServiceType { get; set; }
}
