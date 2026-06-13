using Dispatch.Core.Models;

namespace Dispatch.Core.Abstractions;

public interface IJobQueue
{
    Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default);
}
