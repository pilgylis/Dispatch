using Dispatch.Core.Models;

namespace Dispatch.Core;

/// <summary>
/// Provides methods to create, update, delete, and query scheduled jobs.
/// </summary>
public interface IJobScheduleService
{
    /// <summary>
    /// Schedules a one-time job with strongly-typed arguments to run at a specific point in time.
    /// </summary>
    /// <typeparam name="TArgs">The type of the arguments passed to the job handler.</typeparam>
    /// <param name="runAt">The UTC offset date and time at which the job should execute.</param>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="args">The arguments to serialize and pass to the job handler.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>The ID of the newly created job entry, or <c>null</c> if creation was skipped.</returns>
    Task<string?> CreateOneTimeAsync<TArgs>(DateTimeOffset runAt, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Schedules a one-time job with pre-serialized JSON arguments to run at a specific point in time.
    /// </summary>
    /// <param name="runAt">The UTC offset date and time at which the job should execute.</param>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="argsJson">The JSON-serialized arguments to pass to the job handler, or <c>null</c> if the job takes no arguments.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>The ID of the newly created job entry, or <c>null</c> if creation was skipped.</returns>
    Task<string?> CreateOneTimeAsync(DateTimeOffset runAt, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Schedules a recurring job with strongly-typed arguments based on a cron pattern and optional time window.
    /// </summary>
    /// <typeparam name="TArgs">The type of the arguments passed to the job handler.</typeparam>
    /// <param name="options">The recurrence settings including cron pattern and optional start/end bounds.</param>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="args">The arguments to serialize and pass to the job handler on each execution.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>The ID of the newly created recurring job entry, or <c>null</c> if creation was skipped.</returns>
    Task<string?> CreateRecurringAsync<TArgs>(RecurringOptions options, string jobKey, TArgs args,
        int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Schedules a recurring job with pre-serialized JSON arguments based on a cron pattern and optional time window.
    /// </summary>
    /// <param name="options">The recurrence settings including cron pattern and optional start/end bounds.</param>
    /// <param name="jobKey">The unique key identifying the job handler to invoke.</param>
    /// <param name="argsJson">The JSON-serialized arguments to pass to the job handler on each execution, or <c>null</c> if the job takes no arguments.</param>
    /// <param name="retriesOnFailure">The number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>The ID of the newly created recurring job entry, or <c>null</c> if creation was skipped.</returns>
    Task<string?> CreateRecurringAsync(RecurringOptions options, string jobKey, string? argsJson,
        int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Updates the scheduled run time and retry policy of an existing one-time job.
    /// </summary>
    /// <param name="id">The ID of the job entry to update.</param>
    /// <param name="runAt">The new UTC offset date and time at which the job should execute.</param>
    /// <param name="retriesOnFailure">The new number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    Task UpdateOneTimeAsync(string id, DateTimeOffset runAt, int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Updates the recurrence settings and retry policy of an existing recurring job.
    /// </summary>
    /// <param name="id">The ID of the job entry to update.</param>
    /// <param name="options">The new recurrence settings including cron pattern and optional start/end bounds.</param>
    /// <param name="retriesOnFailure">The new number of times to retry the job if it fails. Defaults to 0.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    Task UpdateRecurringAsync(string id, RecurringOptions options, int retriesOnFailure = 0, CancellationToken token = default);

    /// <summary>
    /// Deletes a scheduled job by its ID, cancelling any future executions.
    /// </summary>
    /// <param name="id">The ID of the job entry to delete.</param>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    Task DeleteAsync(string id, CancellationToken token = default);

    /// <summary>
    /// Returns all jobs that are currently active — pending, running, or scheduled for future execution.
    /// </summary>
    /// <param name="token">A cancellation token to cancel the operation.</param>
    /// <returns>A collection of <see cref="JobDefinition"/> instances representing the active jobs.</returns>
    Task<IEnumerable<JobDefinition>> GetActiveJobs(CancellationToken token = default);
}
