using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dispatch.BackgroundJobBase.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBackgroundJobBase(this IServiceCollection services)
    {
        services.TryAddSingleton<WorkerState>();
        services.TryAddSingleton<IWorkerHealthNotifier, NullWorkerHealthNotifier>();
        return services;
    }
}
