using System.Text.Json;

namespace Dispatch.Core;

public abstract class Job<TArgs> : IJob
{
    private static readonly JsonSerializerOptions _opts = new() { PropertyNameCaseInsensitive = true };

    public Task ExecuteAsync(string? argsJson, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(argsJson))
        {
            if (typeof(TArgs) == typeof(NoArgs))
                return ExecuteAsync((TArgs)(object)new NoArgs(), ct);
            throw new InvalidOperationException(
                $"argsJson is required for {GetType().Name} — TArgs is {typeof(TArgs).Name}");
        }
        var args = JsonSerializer.Deserialize<TArgs>(argsJson, _opts)
            ?? throw new InvalidOperationException($"argsJson deserialised to null for {GetType().Name}");
        return ExecuteAsync(args, ct);
    }

    protected abstract Task ExecuteAsync(TArgs args, CancellationToken ct);
}
