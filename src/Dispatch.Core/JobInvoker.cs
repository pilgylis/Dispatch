using System.Text.Json;
using Dispatch.Core.Extensions;

namespace Dispatch.Core;

public sealed class JobInvoker<TJob, TArgs>(TJob job) : IJob
    where TJob : IJob<TArgs>
{
    public Task ExecuteAsync(string? argsJson, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(argsJson))
        {
            if (typeof(TArgs) == typeof(NoArgs))
                return job.ExecuteAsync((TArgs)(object)new NoArgs(), ct);
            throw new InvalidOperationException(
                $"argsJson is required for {typeof(TJob).Name} — TArgs is {typeof(TArgs).Name}");
        }
        var args = JsonSerializer.Deserialize<TArgs>(argsJson, JsonExtensions.ArgsDeserializerOptions)
            ?? throw new InvalidOperationException($"argsJson deserialised to null for {typeof(TJob).Name}");
        return job.ExecuteAsync(args, ct);
    }
}
