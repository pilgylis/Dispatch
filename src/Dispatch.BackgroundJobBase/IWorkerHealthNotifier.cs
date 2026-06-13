namespace Dispatch.BackgroundJobBase;

public interface IWorkerHealthNotifier
{
    Task WorkerHealthUpdateAsync(string workerId, bool isRunning, DateTime lastExecution,
        DateTime lastMessageReceived, DateTime timestamp, string? serviceType);
}
