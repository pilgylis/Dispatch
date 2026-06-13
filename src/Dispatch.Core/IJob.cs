namespace Dispatch.Core;

public interface IJob
{
    Task ExecuteAsync(string? argsJson, CancellationToken ct);
}
