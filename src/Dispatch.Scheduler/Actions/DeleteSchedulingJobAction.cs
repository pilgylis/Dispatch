using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;

namespace Dispatch.Scheduler.Actions;

public class DeleteSchedulingJobAction(IJobScheduler jobScheduler) : ISchedulerAction
{
    public Task ExecuteAsync(JobDefinition jobDefinition, CancellationToken stoppingToken = default)
        => jobScheduler.DeleteAsync(jobDefinition.Id!, stoppingToken);
}
