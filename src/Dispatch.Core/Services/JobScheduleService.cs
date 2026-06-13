using System.Text.Json;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Exceptions;
using Dispatch.Core.Extensions;
using Dispatch.Core.Models;

namespace Dispatch.Core.Services;

public class JobScheduleService(
    IJobRepository jobRepository,
    IJobQueue jobQueue) : IJobScheduleService
{
    public Task<string?> CreateOneTimeAsync<TArgs>(DateTimeOffset runAt, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default)
        => CreateOneTimeAsync(runAt, jobKey, JsonSerializer.Serialize(args),
            typeof(TArgs).AssemblyQualifiedName, retriesOnFailure, token);

    public Task<string?> CreateOneTimeAsync(DateTimeOffset runAt, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default)
        => CreateOneTimeAsync(runAt, jobKey, argsJson, null, retriesOnFailure, token);

    private async Task<string?> CreateOneTimeAsync(DateTimeOffset runAt, string jobKey, string? argsJson,
        string? argsType, int retriesOnFailure, CancellationToken token)
    {
        var job = new JobDefinition
        {
            JobKey = jobKey,
            ArgsJson = argsJson,
            ArgsType = argsType,
            RetriesOnFailure = retriesOnFailure,
            RunAt = runAt,
            SchedulingType = ScheduleActionType.Add,
            Status = JobStatus.ScheduleQueued
        };
        job = await jobRepository.CreateAsync(job, token);
        await jobQueue.PublishAsync(job, DispatchConstants.SchedulerQueue, token);
        return job.Id;
    }

    public Task<string?> CreateRecurringAsync<TArgs>(RecurringOptions options, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default)
        => CreateRecurringAsync(options, jobKey, JsonSerializer.Serialize(args),
            typeof(TArgs).AssemblyQualifiedName, retriesOnFailure, token);

    public Task<string?> CreateRecurringAsync(RecurringOptions options, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default)
        => CreateRecurringAsync(options, jobKey, argsJson, null, retriesOnFailure, token);

    private async Task<string?> CreateRecurringAsync(RecurringOptions options, string jobKey,
        string? argsJson, string? argsType, int retriesOnFailure, CancellationToken token)
    {
        var job = new JobDefinition
        {
            JobKey = jobKey,
            ArgsJson = argsJson,
            ArgsType = argsType,
            RetriesOnFailure = retriesOnFailure,
            CronPattern = options.CronPattern,
            RecurringStartDate = options.StartAt ?? DateTimeOffset.UtcNow,
            RecurringEndDate = options.EndAt,
            SchedulingType = ScheduleActionType.Add,
            Status = JobStatus.ScheduleQueued
        };
        job = await jobRepository.CreateAsync(job, token);
        await jobQueue.PublishAsync(job, DispatchConstants.SchedulerQueue, token);
        return job.Id;
    }

    public async Task UpdateOneTimeAsync(string id, DateTimeOffset runAt, int retriesOnFailure = 0, CancellationToken token = default)
    {
        var persistedJob = await jobRepository.GetByIdAsync(id, token);
        if (persistedJob == null) return;

        if (!JobStatus.ScheduleQueued.Equals(persistedJob.Status, StringComparison.InvariantCulture)
            && !JobStatus.Scheduled.Equals(persistedJob.Status, StringComparison.InvariantCulture))
            throw new JobException("Can only update a Scheduling Job if its state is either ScheduleQueued or Scheduled");

        persistedJob.RunAt = runAt;
        persistedJob.RetriesOnFailure = retriesOnFailure;
        await jobRepository.UpdateAsync(persistedJob, token);

        var notifyJob = new JobDefinition { Id = persistedJob.Id, RunAt = runAt, RetriesOnFailure = retriesOnFailure, SchedulingType = ScheduleActionType.Update };
        await jobQueue.PublishAsync(notifyJob, DispatchConstants.SchedulerQueue, token);
    }

    public async Task UpdateRecurringAsync(string id, RecurringOptions options, int retriesOnFailure = 0, CancellationToken token = default)
    {
        var persistedJob = await jobRepository.GetByIdAsync(id, token);
        if (persistedJob == null) return;

        if (!JobStatus.ScheduleQueued.Equals(persistedJob.Status, StringComparison.InvariantCulture)
            && !JobStatus.Scheduled.Equals(persistedJob.Status, StringComparison.InvariantCulture))
            throw new JobException("Can only update a Scheduling Job if its state is either ScheduleQueued or Scheduled");

        persistedJob.RetriesOnFailure = retriesOnFailure;
        persistedJob.CronPattern = options.CronPattern;
        persistedJob.RecurringStartDate = options.StartAt;
        persistedJob.RecurringEndDate = options.EndAt;
        await jobRepository.UpdateAsync(persistedJob, token);

        var notifyJob = new JobDefinition { Id = persistedJob.Id, RetriesOnFailure = retriesOnFailure, CronPattern = options.CronPattern, RecurringStartDate = options.StartAt, RecurringEndDate = options.EndAt, SchedulingType = ScheduleActionType.Update };
        await jobQueue.PublishAsync(notifyJob, DispatchConstants.SchedulerQueue, token);
    }

    public async Task DeleteAsync(string id, CancellationToken token = default)
    {
        await jobRepository.DeleteAsync(id, token);
        var notifyJob = new JobDefinition { Id = id, SchedulingType = ScheduleActionType.Delete };
        await jobQueue.PublishAsync(notifyJob, DispatchConstants.SchedulerQueue, token);
    }

    public Task<IEnumerable<JobDefinition>> GetActiveJobs(CancellationToken token = default)
        => jobRepository.GetActiveJobsAsync(token);
}
