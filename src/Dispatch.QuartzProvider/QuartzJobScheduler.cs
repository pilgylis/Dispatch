using Dispatch.Core;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Exceptions;
using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Dispatch.QuartzProvider;

public class QuartzJobScheduler(
    ISchedulerFactory schedulerFactory,
    IQuartzJobHelper quartzJobHelper,
    IJobRepository jobRepository,
    ILogger<QuartzJobScheduler> logger) : IJobScheduler
{
    public async Task ScheduleAsync(JobDefinition job, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        var jobKey = new JobKey(job.Id!);

        if (await scheduler.CheckExists(jobKey, ct))
        {
            logger.LogWarning("Job {JobId} already scheduled, skipping.", job.Id);
            return;
        }

        var detail = quartzJobHelper.CreateJob(job);
        var trigger = quartzJobHelper.CreateTrigger(job);

        if (trigger == null)
            throw new JobException($"Invalid schedule settings for job {job.Id}");

        await scheduler.ScheduleJob(detail, trigger, ct);
        await jobRepository.UpdateSchedulingAsync(job.Id!, JobStatus.Scheduled, ct);
        logger.LogInformation("Job {JobId} scheduled.", job.Id);
    }

    public async Task UpdateAsync(JobDefinition job, CancellationToken ct = default)
    {
        await DeleteAsync(job.Id!, ct);
        await ScheduleAsync(job, ct);
    }

    public async Task DeleteAsync(string jobId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.UnscheduleJob(new TriggerKey(jobId), ct);
        await scheduler.DeleteJob(new JobKey(jobId), ct);
        logger.LogInformation("Job {JobId} deleted from scheduler.", jobId);
    }

    public async Task LoadActiveJobsAsync(CancellationToken ct = default)
    {
        var jobs = await jobRepository.GetActiveJobsAsync(ct);
        foreach (var job in jobs)
        {
            try { await ScheduleAsync(job, ct); }
            catch (Exception ex) { logger.LogError(ex, "Failed to reload job {JobId}", job.Id); }
        }
    }
}
