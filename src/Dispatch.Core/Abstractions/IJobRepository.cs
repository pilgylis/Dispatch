using Dispatch.Core.Models;

namespace Dispatch.Core.Abstractions;

public interface IJobRepository
{
    Task<JobDefinition> CreateAsync(JobDefinition job, CancellationToken ct = default);
    Task<JobDefinition?> GetByIdAsync(string id, CancellationToken ct = default);
    Task UpdateStatusAsync(string id, string status,
        DateTimeOffset? startedAt = null, DateTimeOffset? completedAt = null,
        string? errorMessage = null, string? errorDetails = null,
        CancellationToken ct = default);
    Task UpdateSchedulingAsync(string id, string status, CancellationToken ct = default);
    Task UpdateAsync(JobDefinition job, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<JobDefinition>> GetActiveJobsAsync(CancellationToken ct = default);
    Task<IEnumerable<JobDefinition>> GetByStatusAsync(string status, int limit = 10_000, CancellationToken ct = default);
}
