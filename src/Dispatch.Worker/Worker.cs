using Dispatch.BackgroundJobBase;
using Dispatch.Core;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dispatch.Worker;

public class Worker(
    ILogger<Worker> logger,
    IServiceProvider serviceProvider,
    IOptions<SubscriptionOptions> options)
    : SubscriptionWorkerBase<JobDefinition>(logger, serviceProvider, options)
{
    protected override async Task HandleMessage(JobDefinition jobDefinition, IServiceProvider scopedProvider, CancellationToken stoppingToken)
    {
        if (string.IsNullOrEmpty(jobDefinition.JobKey))
        {
            logger.LogError("Missing JobKey. MessageId: {MessageId}", jobDefinition.Id);
            return;
        }

        var repository = scopedProvider.GetRequiredService<IJobRepository>();
        var registry = scopedProvider.GetRequiredService<IJobMetadataRegistry>();

        var metadata = registry.GetJobMetadata(jobDefinition.JobKey);
        if (metadata is null)
        {
            logger.LogError("No job registered for key '{JobKey}'.", jobDefinition.JobKey);
            await repository.UpdateStatusAsync(jobDefinition.Id!, JobStatus.Failed,
                DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
                $"No job registered for key '{jobDefinition.JobKey}'", null, stoppingToken);
            return;
        }

        var jobType = Type.GetType(metadata.TypeName!);
        if (jobType is null)
        {
            logger.LogError("Cannot resolve CLR type '{TypeName}' for job '{JobKey}'.", metadata.TypeName, jobDefinition.JobKey);
            return;
        }
        var job = scopedProvider.GetRequiredService(jobType) as IJob;
        if (job is null)
        {
            logger.LogError("Failed to resolve job '{JobKey}' from DI.", jobDefinition.JobKey);
            return;
        }

        await repository.UpdateStatusAsync(jobDefinition.Id!, JobStatus.Running,
            DateTimeOffset.UtcNow, null, null, null, stoppingToken);

        try
        {
            await job.ExecuteAsync(jobDefinition.ArgsJson, stoppingToken);

            await repository.UpdateStatusAsync(jobDefinition.Id!, JobStatus.Completed,
                null, DateTimeOffset.UtcNow, null, null, stoppingToken);

            logger.LogInformation("Job '{JobKey}' ({MessageId}) completed successfully.", jobDefinition.JobKey, jobDefinition.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Job '{JobKey}' ({MessageId}) failed.", jobDefinition.JobKey, jobDefinition.Id);
            await repository.UpdateStatusAsync(jobDefinition.Id!, JobStatus.Failed,
                null, DateTimeOffset.UtcNow, ex.Message, ex.ToString(), stoppingToken);
        }
    }
}
