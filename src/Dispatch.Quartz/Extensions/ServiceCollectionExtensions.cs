using Dispatch.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Dispatch.Quartz.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddQuartzJobScheduler(this IServiceCollection services)
    {
        services.AddSingleton<IQuartzJobHelper, QuartzJobHelper>();
        services.AddScoped<ScheduleExecutionJob>();
        services.AddSingleton<IJobScheduler, QuartzJobScheduler>();

        services.AddQuartz(q =>
        {
            q.SchedulerId = "dispatch-scheduler";
            q.UseInMemoryStore();
            q.UseDefaultThreadPool(tp => tp.MaxConcurrency = 10);
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
        return services;
    }
}
