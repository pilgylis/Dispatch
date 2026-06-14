using Dispatch.Core.Models;

namespace Dispatch.Core;

/// <summary>
/// Provides methods to enqueue and schedule jobs for background processing.
/// </summary>
public interface IJobDispatcher
{
    /// <summary>
    /// Enqueues a job with strongly-typed arguments for immediate execution.
    /// </summary>
    /// <typeparam name="TArgs">The type of the arguments passed to the job handler.</typeparam>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="args">The arguments to serialize and pass to the job handler.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the dispatch operation.</param>
    /// <returns>The ID of the newly created job entry.</returns>
    Task<string> DispatchAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Enqueues a job that will only run if no other job with the same key is currently active or pending.
    /// </summary>
    /// <typeparam name="TArgs">The type of the arguments passed to the job handler.</typeparam>
    /// <param name="jobKey">The unique key identifying the job handler to invoke. Used as the singleton discriminator.</param>
    /// <param name="args">The arguments to serialize and pass to the job handler.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the dispatch operation.</param>
    /// <returns>The ID of the existing or newly created singleton job entry.</returns>
    Task<string> DispatchSingletonAsync<TArgs>(string jobKey, TArgs args, int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Enqueues a job with pre-serialized JSON arguments for immediate execution.
    /// </summary>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="argsJson">The JSON-serialized arguments to pass to the job handler, or <c>null</c> if the job takes no arguments.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the dispatch operation.</param>
    /// <returns>The ID of the newly created job entry.</returns>
    Task<string> DispatchAsync(string jobKey, string? argsJson, int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Persists a fully configured <see cref="JobDefinition"/> for scheduled or recurring execution.
    /// Use this overload when you need control over run time, cron pattern, recurrence window, or other scheduling metadata.
    /// </summary>
    /// <param name="job">The job definition describing the handler, arguments, schedule, and retry policy.</param>
    /// <param name="token">A cancellation token to cancel the dispatch operation.</param>
    /// <returns>The ID of the newly created job entry.</returns>
    Task<string> DispatchScheduledAsync(JobDefinition job, CancellationToken token = default);
}
