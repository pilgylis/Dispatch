using Dispatch.Core.Models;

namespace Dispatch.Core;

public interface IJobDispatcher
{
    Task<string> DispatchAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default);
    Task<string> DispatchSingletonAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default);
    Task<string> DispatchAsync(string jobKey, string? argsJson, int retriesOnFailure = 0, CancellationToken token = default);
    Task<string> DispatchScheduledAsync(JobDefinition job, CancellationToken token = default);
}
