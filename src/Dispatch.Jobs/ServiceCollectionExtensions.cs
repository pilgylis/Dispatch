using Dispatch.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.Jobs;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDemoJobs(this IServiceCollection services)
    {
        services.AddJob<DemoJob>();
        services.AddJob<CounterJob>();
        services.AddJob<SlowJob>();
        return services;
    }

    public static IServiceCollection AddDemoJobsMetadata(this IServiceCollection services)
    {
        services.AddJobMetadata<DemoJob>();
        services.AddJobMetadata<CounterJob>();
        services.AddJobMetadata<SlowJob>();
        return services;
    }
}
