using Dispatch.Core.Models;

namespace Dispatch.Core.Abstractions;

public interface IJobScheduler
{
    Task ScheduleAsync(JobDefinition job, CancellationToken ct = default);
    Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
    Task DeleteAsync(string jobId, CancellationToken ct = default);
    Task LoadActiveJobsAsync(CancellationToken ct = default);
}
