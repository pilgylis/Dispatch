namespace Dispatch.Core;

public interface IJob
{
    Task ExecuteAsync(string? argsJson, CancellationToken ct);
}

public interface IJob<TArgs>
{
    Task ExecuteAsync(TArgs args, CancellationToken ct);
}
