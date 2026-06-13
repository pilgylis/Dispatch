namespace Dispatch.BackgroundJobBase;

public class WorkerState
{
    public bool IsRunning { get; set; }
    public DateTime LastExecution { get; set; }
    public DateTime LastMessageReceived { get; set; } = new DateTime(1753, 1, 1, 0, 0, 0, DateTimeKind.Utc);
}
