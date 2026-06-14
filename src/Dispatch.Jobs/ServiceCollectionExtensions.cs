using Dispatch.Core;
using Dispatch.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.Jobs;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDemoJobs(this IServiceCollection services)
    {
        services.AddJob<DemoJob, NoArgs>();
        services.AddJob<CounterJob, CounterArgs>();
        services.AddJob<SlowJob, SlowJobArgs>();
        return services;
    }

    public static IServiceCollection AddDemoJobsMetadata(this IServiceCollection services)
    {
        services.AddJobMetadata<DemoJob, NoArgs>();
        services.AddJobMetadata<CounterJob, CounterArgs>();
        services.AddJobMetadata<SlowJob, SlowJobArgs>();
        return services;
    }
}
