using Dispatch.Core;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Dispatch.QuartzProvider;

public class ScheduleExecutionJob(
    ILogger<ScheduleExecutionJob> logger,
    IJobDispatcher jobDispatcher,
    IJobRepository jobRepository) : Quartz.IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var job = await GetDefinitionFromContext(context);
        if (job is null)
        {
            logger.LogError("Scheduling task not found.");
            return;
        }

        if (!JobStatus.Scheduled.Equals(job.Status, StringComparison.Ordinal))
        {
            logger.LogError("Scheduling task {TaskId} not in Scheduled state (found: {Status})", job.Id, job.Status);
            return;
        }

        await jobDispatcher.DispatchScheduledAsync(job, context.CancellationToken);
    }

    private Task<JobDefinition?> GetDefinitionFromContext(IJobExecutionContext context)
    {
        var jobId = context.MergedJobDataMap.GetString("JobId");
        if (string.IsNullOrEmpty(jobId)) return Task.FromResult((JobDefinition?)null);
        return jobRepository.GetByIdAsync(jobId, context.CancellationToken);
    }
}
