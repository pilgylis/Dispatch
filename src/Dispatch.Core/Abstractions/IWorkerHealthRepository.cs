using Dispatch.Core.Models;

namespace Dispatch.Core.Abstractions;

public interface IWorkerHealthRepository
{
    Task UpsertAsync(WorkerHealthRecord record, CancellationToken ct = default);
    Task<IEnumerable<WorkerHealthRecord>> GetAllAsync(CancellationToken ct = default);
}
