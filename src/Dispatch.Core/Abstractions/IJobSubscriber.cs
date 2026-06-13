namespace Dispatch.Core.Abstractions;

public interface IJobSubscriber
{
    IDisposable Subscribe(string queueName, Func<string, Task> handler);
}
