using Dispatch.Core.Models;

namespace Dispatch.Scheduler.Actions;

public interface ISchedulerAction
{
    Task ExecuteAsync(JobDefinition jobDefinition, CancellationToken stoppingToken = default);
}
