using Dispatch.BackgroundJobBase;
using Dispatch.Core;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Dispatch.Scheduler.Actions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dispatch.Scheduler;

public class Scheduler(
    ILogger<Scheduler> logger,
    IServiceProvider serviceProvider,
    IOptions<SubscriptionOptions> options)
    : SubscriptionWorkerBase<JobDefinition>(logger, serviceProvider, options)
{
    private readonly Dictionary<string, Type> _actionDictionary = new()
    {
        { ScheduleActionType.Add, typeof(AddSchedulingJobAction) },
        { ScheduleActionType.Update, typeof(UpdateSchedulingJobAction) },
        { ScheduleActionType.Delete, typeof(DeleteSchedulingJobAction) }
    };

    protected override async Task OnStart(IServiceProvider scopedProvider)
    {
        var jobScheduler = scopedProvider.GetRequiredService<IJobScheduler>();
        await jobScheduler.LoadActiveJobsAsync();
    }

    protected override async Task HandleMessage(JobDefinition jobDefinition, IServiceProvider scopedProvider, CancellationToken stoppingToken)
    {
        if (string.IsNullOrEmpty(jobDefinition.SchedulingType)
            || !_actionDictionary.TryGetValue(jobDefinition.SchedulingType, out var actionType))
        {
            logger.LogError("Corrupted scheduling job. MessageId: {MessageId}", jobDefinition.Id);
            return;
        }

        if (scopedProvider.GetRequiredService(actionType) is not ISchedulerAction action)
        {
            logger.LogError("Failed to resolve action from DI. MessageId: {MessageId}", jobDefinition.Id);
            return;
        }

        await action.ExecuteAsync(jobDefinition, stoppingToken);
    }
}
