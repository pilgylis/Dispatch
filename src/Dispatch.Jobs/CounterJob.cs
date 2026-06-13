using System.ComponentModel.DataAnnotations;
using Dispatch.Core;
using Microsoft.Extensions.Logging;

namespace Dispatch.Jobs;

public record CounterArgs
{
    [Range(1, 100)]
    public int Count { get; init; } = 5;
}

[Job("counter-job")]
public class CounterJob(ILogger<CounterJob> logger) : Job<CounterArgs>
{
    protected override async Task ExecuteAsync(CounterArgs args, CancellationToken ct)
    {
        logger.LogInformation("CounterJob: counting to {Count}", args.Count);
        for (var i = 1; i <= args.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            logger.LogInformation("CounterJob: step {Step}/{Total}", i, args.Count);
            await Task.Delay(500, ct);
        }
        logger.LogInformation("CounterJob: done.");
    }
}
