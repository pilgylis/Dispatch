using Dispatch.Core.Abstractions;
using Dispatch.Core.Builders;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.RabbitMq.Extensions;

public static class ServiceCollectionExtensions
{
    public static IDispatchMessagingBuilder UseRabbitMq(this IDispatchMessagingBuilder builder, string connectionString)
    {
        builder.Services.Configure<RabbitMqOptions>(o => o.ConnectionString = connectionString);
        builder.Services.AddSingleton<RabbitMqJobQueue>();
        builder.Services.AddSingleton<IJobQueue>(sp => sp.GetRequiredService<RabbitMqJobQueue>());
        builder.Services.AddSingleton<IJobSubscriber>(sp => sp.GetRequiredService<RabbitMqJobQueue>());
        return builder;
    }
}
