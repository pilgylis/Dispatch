using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Dispatch.EntityFramework.Repositories;

public class EfJobRepository(DispatchDbContext context) : IJobRepository
{
    public async Task<JobDefinition> CreateAsync(JobDefinition job, CancellationToken ct = default)
    {
        context.JobDefinitions.Add(job);
        await context.SaveChangesAsync(ct);
        return job;
    }

    public Task<JobDefinition?> GetByIdAsync(string id, CancellationToken ct = default)
        => context.JobDefinitions.FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task UpdateStatusAsync(string id, string status,
        DateTimeOffset? startedAt = null, DateTimeOffset? completedAt = null,
        string? errorMessage = null, string? errorDetails = null,
        CancellationToken ct = default)
    {
        var job = await context.JobDefinitions.FirstOrDefaultAsync(j => j.Id == id, ct);
        if (job is null) return;

        job.Status = status;
        if (startedAt.HasValue) job.StartedAt = startedAt;
        if (completedAt.HasValue) job.CompletedAt = completedAt;
        if (errorMessage is not null) job.ErrorMessage = errorMessage;
        if (errorDetails is not null) job.ErrorDetails = errorDetails;

        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateSchedulingAsync(string id, string status, CancellationToken ct = default)
    {
        var job = await context.JobDefinitions.FirstOrDefaultAsync(j => j.Id == id, ct);
        if (job is null) return;
        job.Status = status;
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(JobDefinition job, CancellationToken ct = default)
    {
        context.JobDefinitions.Update(job);
        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        await context.JobDefinitions.Where(j => j.Id == id).ExecuteDeleteAsync(ct);
    }

    public async Task<IEnumerable<JobDefinition>> GetActiveJobsAsync(CancellationToken ct = default)
    {
        var utcNow = DateTimeOffset.UtcNow;
        var activeStatuses = new[] { Core.JobStatus.Queued, Core.JobStatus.Scheduled, Core.JobStatus.ScheduleQueued, Core.JobStatus.Running };
        return await context.JobDefinitions
            .Where(j => activeStatuses.Contains(j.Status!) &&
                (j.RunAt >= utcNow ||
                 (j.CronPattern != null &&
                  (j.RecurringEndDate >= utcNow || j.RecurringEndDate == null))))
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<JobDefinition>> GetByStatusAsync(string status, int limit = 10_000, CancellationToken ct = default)
    {
        return await context.JobDefinitions
            .Where(j => j.Status == status)
            .OrderByDescending(j => status == Core.JobStatus.Running ? j.StartedAt : j.CompletedAt)
            .Take(limit)
            .ToListAsync(ct);
    }
}
