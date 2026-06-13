using System.ComponentModel.DataAnnotations;
using Dispatch.Core;
using Microsoft.Extensions.Logging;

namespace Dispatch.Jobs;

public record SlowJobArgs
{
    [Range(1, 300)]
    public int DelaySeconds { get; init; } = 10;
}

[Job("slow-job")]
public class SlowJob(ILogger<SlowJob> logger) : Job<SlowJobArgs>
{
    protected override async Task ExecuteAsync(SlowJobArgs args, CancellationToken ct)
    {
        logger.LogInformation("SlowJob: sleeping for {Seconds}s", args.DelaySeconds);
        await Task.Delay(TimeSpan.FromSeconds(args.DelaySeconds), ct);
        logger.LogInformation("SlowJob: awoke after {Seconds}s", args.DelaySeconds);
    }
}
