using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.Core.Builders;

internal sealed class DispatchBuilder : IDispatchBuilder
{
    public IServiceCollection Services { get; }

    internal DispatchBuilder(IServiceCollection services) => Services = services;

    public IDispatchPersistenceBuilder AddPersistence() => new DispatchPersistenceBuilder(Services);
    public IDispatchMessagingBuilder AddMessaging() => new DispatchMessagingBuilder(Services);
}

internal sealed class DispatchPersistenceBuilder : IDispatchPersistenceBuilder
{
    public IServiceCollection Services { get; }
    internal DispatchPersistenceBuilder(IServiceCollection services) => Services = services;
}

internal sealed class DispatchMessagingBuilder : IDispatchMessagingBuilder
{
    public IServiceCollection Services { get; }
    internal DispatchMessagingBuilder(IServiceCollection services) => Services = services;
}
