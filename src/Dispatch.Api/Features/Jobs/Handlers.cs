using Dispatch.Core;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;

namespace Dispatch.Api.Features.Jobs;

public class GetJobExecutionsHandler(IJobRepository jobRepository)
{
    public async Task<IEnumerable<JobExecutionDto>> Handle(string status, CancellationToken ct)
    {
        var jobs = await jobRepository.GetByStatusAsync(status, ct: ct);
        var isFailed = status == JobStatus.Failed;
        return jobs.Select(j => new JobExecutionDto(
            j.Id,
            j.JobKey ?? string.Empty,
            j.Status ?? string.Empty,
            j.StartedAt,
            j.CompletedAt,
            isFailed ? j.ErrorMessage : null,
            isFailed ? j.ErrorDetails : null,
            j.TriggeredBy,
            j.TriggerSource));
    }
}

public class GetWorkersHandler(IWorkerHealthRepository workerHealthRepository)
{
    public async Task<IEnumerable<WorkerHealthDto>> Handle(CancellationToken ct)
    {
        var workers = await workerHealthRepository.GetAllAsync(ct);
        return workers.Select(w => new WorkerHealthDto(
            w.WorkerId, w.IsRunning, w.LastExecution, w.LastMessageReceived, w.Timestamp, w.ServiceType));
    }
}

public class CreateScheduledJobHandler(IJobScheduleService scheduleService)
{
    public Task<string?> Handle(CreateScheduledJobRequest req, CancellationToken ct)
        => scheduleService.CreateOneTimeAsync(req.ScheduledAt, req.JobKey, req.ArgsJson, token: ct);
}

public class CreateRecurringJobHandler(IJobScheduleService scheduleService)
{
    public Task<string?> Handle(CreateRecurringJobRequest req, CancellationToken ct)
        => scheduleService.CreateRecurringAsync(
            new RecurringOptions { CronPattern = req.CronExpression },
            req.JobKey, req.ArgsJson, token: ct);
}
