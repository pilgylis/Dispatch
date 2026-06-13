using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;

namespace Dispatch.BackgroundJobBase;

public class WorkerHealthTickHandler(
    IWorkerHealthRepository repository,
    IEnumerable<IWorkerHealthNotifier> notifiers,
    ILogger<WorkerHealthTickHandler> logger)
{
    private static readonly DateTime _defaultMin = new(1753, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public async Task Handle(string workerId, bool isRunning, DateTime lastExecution,
        DateTime lastMessageReceived, DateTime timestamp, string? serviceType, CancellationToken ct)
    {
        try
        {
            await repository.UpsertAsync(new WorkerHealthRecord
            {
                WorkerId = workerId,
                IsRunning = isRunning,
                LastExecution = lastExecution,
                LastMessageReceived = lastMessageReceived,
                Timestamp = timestamp,
                ServiceType = serviceType
            }, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to persist worker health for {WorkerId}", workerId);
        }

        foreach (var notifier in notifiers)
        {
            try
            {
                await notifier.WorkerHealthUpdateAsync(workerId, isRunning, lastExecution, lastMessageReceived, timestamp, serviceType);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to notify worker health for {WorkerId}", workerId);
            }
        }
    }
}
