using Dispatch.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.RabbitMq.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqJobQueue(this IServiceCollection services,
        Action<RabbitMqOptions>? configure = null)
    {
        if (configure != null)
            services.Configure(configure);

        services.AddSingleton<RabbitMqJobQueue>();
        services.AddSingleton<IJobQueue>(sp => sp.GetRequiredService<RabbitMqJobQueue>());
        services.AddSingleton<IJobSubscriber>(sp => sp.GetRequiredService<RabbitMqJobQueue>());
        return services;
    }
}
