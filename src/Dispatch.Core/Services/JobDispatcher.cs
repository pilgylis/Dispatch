using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Exceptions;
using Dispatch.Core.Extensions;
using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;

namespace Dispatch.Core.Services;

public class JobDispatcher(
    ILogger<JobDispatcher> logger,
    IJobRepository jobRepository,
    IJobQueue jobQueue,
    IJobUserContext jobUserContext,
    IJobMetadataRegistry jobMetadataRegistry) : IJobDispatcher
{
    private static readonly JsonSerializerOptions _deserializeOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> DispatchAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default)
    {
        var job = CreateValidatedJob(jobKey, args, retriesOnFailure);
        await PersistAndPublish(job, DispatchConstants.WorkerQueue, "Dispatching job: {JobKey}", token);
        return job.Id;
    }

    public async Task<string> DispatchSingletonAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default)
    {
        var job = CreateValidatedJob(jobKey, args, retriesOnFailure);
        await PersistAndPublish(job, DispatchConstants.WorkerSingletonQueue, "Dispatching singleton job: {JobKey}", token);
        return job.Id;
    }

    public async Task<string> DispatchAsync(string jobKey, string? argsJson, int retriesOnFailure = 0, CancellationToken token = default)
    {
        var metadata = jobMetadataRegistry.GetJobMetadata(jobKey);
        ValidateRawArgs(jobKey, metadata, argsJson);
        var userName = jobUserContext.GetCurrentUserName();

        var job = new JobDefinition
        {
            JobKey = jobKey,
            ArgsJson = argsJson,
            ArgsType = metadata!.ArgsType,
            TriggeredBy = userName ?? "system",
            TriggerSource = userName != null ? TriggerSources.User : TriggerSources.System,
            RetriesOnFailure = retriesOnFailure,
            Status = JobStatus.Queued
        };

        await PersistAndPublish(job, DispatchConstants.WorkerQueue, "Dispatching job: {JobKey}", token);
        return job.Id;
    }

    public async Task<string> DispatchScheduledAsync(JobDefinition job, CancellationToken token = default)
    {
        if (job.RunAt.HasValue)
        {
            await jobRepository.UpdateSchedulingAsync(job.Id, JobStatus.Queued, token);
            await jobQueue.PublishAsync(job, DispatchConstants.WorkerQueue, token);
            return string.Empty;
        }

        // Recurring: create a child job for the worker
        var childJob = new JobDefinition
        {
            JobKey = job.JobKey,
            ArgsJson = job.ArgsJson,
            ArgsType = job.ArgsType,
            TriggeredBy = job.TriggeredBy,
            TriggerSource = TriggerSources.Scheduler,
            RetriesOnFailure = job.RetriesOnFailure,
            Status = JobStatus.Queued,
            ParentId = job.Id
        };
        childJob = await jobRepository.CreateAsync(childJob, token);

        logger.LogInformation("Recurring job {ParentId} fired — child {ChildId} queued", job.Id, childJob.Id);
        await jobQueue.PublishAsync(childJob, DispatchConstants.WorkerQueue, token);
        return childJob.Id;
    }

    private JobDefinition CreateValidatedJob<TArgs>(string jobKey, TArgs args, int retriesOnFailure)
    {
        ValidateArgs(args!);
        var userName = jobUserContext.GetCurrentUserName();
        return new JobDefinition
        {
            JobKey = jobKey,
            ArgsJson = JsonSerializer.Serialize(args),
            ArgsType = typeof(TArgs).AssemblyQualifiedName,
            TriggeredBy = userName ?? "system",
            TriggerSource = userName != null ? TriggerSources.User : TriggerSources.System,
            RetriesOnFailure = retriesOnFailure,
            Status = JobStatus.Queued
        };
    }

    private async Task PersistAndPublish(JobDefinition job, string queueName, string logMessage, CancellationToken token)
    {
        job = await jobRepository.CreateAsync(job, token);
        logger.LogInformation(logMessage, job.JobKey);
        await jobQueue.PublishAsync(job, queueName, token);
    }

    private static void ValidateRawArgs(string jobKey, JobMetadata? metadata, string? argsJson)
    {
        if (metadata is null)
            throw new JobArgsValidationException([new JobArgsValidationError(string.Empty, $"No metadata registered for job '{jobKey}'.")]);

        var argsType = Type.GetType(metadata.ArgsType ?? string.Empty);
        if (argsType is null)
            throw new JobArgsValidationException([new JobArgsValidationError(string.Empty, $"ArgsType '{metadata.ArgsType}' for job '{jobKey}' could not be resolved.")]);

        if (argsType != typeof(NoArgs) && string.IsNullOrWhiteSpace(argsJson))
            throw new JobArgsValidationException([new JobArgsValidationError(string.Empty, "argsJson is required for this job.")]);

        if (string.IsNullOrWhiteSpace(argsJson)) return;

        var args = JsonSerializer.Deserialize(argsJson, argsType, _deserializeOptions)
            ?? throw new JobArgsValidationException([new JobArgsValidationError(string.Empty, "argsJson deserialised to null.")]);

        ValidateArgs(args);
    }

    private static void ValidateArgs(object args)
    {
        var context = new ValidationContext(args);
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(args, context, results, validateAllProperties: true)) return;

        var errors = results
            .Select(r => new JobArgsValidationError(r.MemberNames.FirstOrDefault() ?? string.Empty, r.ErrorMessage ?? string.Empty))
            .ToList().AsReadOnly();
        throw new JobArgsValidationException(errors);
    }
}
