using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;

namespace Dispatch.Scheduler.Actions;

public class AddSchedulingJobAction(IJobScheduler jobScheduler) : ISchedulerAction
{
    public Task ExecuteAsync(JobDefinition jobDefinition, CancellationToken stoppingToken = default)
        => jobScheduler.ScheduleAsync(jobDefinition, stoppingToken);
}
