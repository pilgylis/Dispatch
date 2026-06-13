using Dispatch.Core.Models;

namespace Dispatch.Core;

public interface IJobScheduleService
{
    Task<string?> CreateOneTimeAsync<TArgs>(DateTimeOffset runAt, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default);
    Task<string?> CreateOneTimeAsync(DateTimeOffset runAt, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default);
    Task<string?> CreateRecurringAsync<TArgs>(RecurringOptions options, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default);
    Task<string?> CreateRecurringAsync(RecurringOptions options, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default);
    Task UpdateOneTimeAsync(string id, DateTimeOffset runAt, int retriesOnFailure = 0, CancellationToken token = default);
    Task UpdateRecurringAsync(string id, RecurringOptions options, int retriesOnFailure = 0, CancellationToken token = default);
    Task DeleteAsync(string id, CancellationToken token = default);
    Task<IEnumerable<JobDefinition>> GetActiveJobs(CancellationToken token = default);
}
