namespace Dispatch.BackgroundJobBase;

public class NullWorkerHealthNotifier : IWorkerHealthNotifier
{
    public Task WorkerHealthUpdateAsync(string workerId, bool isRunning, DateTime lastExecution,
        DateTime lastMessageReceived, DateTime timestamp, string? serviceType)
        => Task.CompletedTask;
}
