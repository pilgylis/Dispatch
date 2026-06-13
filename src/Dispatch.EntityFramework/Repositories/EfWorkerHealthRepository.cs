using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Dispatch.EntityFramework.Repositories;

public class EfWorkerHealthRepository(DispatchDbContext context) : IWorkerHealthRepository
{
    public async Task UpsertAsync(WorkerHealthRecord record, CancellationToken ct = default)
    {
        var existing = await context.WorkerHealthRecords
            .FirstOrDefaultAsync(w => w.WorkerId == record.WorkerId, ct);

        if (existing != null)
        {
            existing.IsRunning = record.IsRunning;
            existing.LastExecution = record.LastExecution;
            existing.LastMessageReceived = record.LastMessageReceived;
            existing.Timestamp = record.Timestamp;
            existing.ServiceType = record.ServiceType;
        }
        else
        {
            context.WorkerHealthRecords.Add(record);
        }

        await context.SaveChangesAsync(ct);
    }

    public async Task<IEnumerable<WorkerHealthRecord>> GetAllAsync(CancellationToken ct = default)
        => await context.WorkerHealthRecords.ToListAsync(ct);
}
