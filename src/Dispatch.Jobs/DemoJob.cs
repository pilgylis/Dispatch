using Dispatch.Core;
using Microsoft.Extensions.Logging;

namespace Dispatch.Jobs;

[Job("demo-job")]
public class DemoJob(ILogger<DemoJob> logger) : Job<NoArgs>
{
    protected override async Task ExecuteAsync(NoArgs args, CancellationToken ct)
    {
        logger.LogInformation("DemoJob starting...");
        await Task.Delay(500, ct);
        logger.LogInformation("DemoJob completed.");
    }
}
