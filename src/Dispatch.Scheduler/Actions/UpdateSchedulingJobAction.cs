using Dispatch.Core.Models;

namespace Dispatch.Scheduler.Actions;

public class UpdateSchedulingJobAction(
    AddSchedulingJobAction addAction,
    DeleteSchedulingJobAction deleteAction) : ISchedulerAction
{
    public async Task ExecuteAsync(JobDefinition jobDefinition, CancellationToken stoppingToken = default)
    {
        await deleteAction.ExecuteAsync(jobDefinition, stoppingToken);
        await addAction.ExecuteAsync(jobDefinition, stoppingToken);
    }
}
