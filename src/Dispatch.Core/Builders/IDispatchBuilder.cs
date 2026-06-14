using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.Core.Builders;

public interface IDispatchBuilder
{
    IServiceCollection Services { get; }
    IDispatchPersistenceBuilder AddPersistence();
    IDispatchMessagingBuilder AddMessaging();
}

public interface IDispatchPersistenceBuilder
{
    IServiceCollection Services { get; }
}

public interface IDispatchMessagingBuilder
{
    IServiceCollection Services { get; }
}
