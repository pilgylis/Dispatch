using Dispatch.Core.Abstractions;
using Dispatch.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dispatch.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDispatchCore(this IServiceCollection services)
    {
        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.TryAddTransient<IJobDispatcher, JobDispatcher>();
        services.TryAddTransient<IJobScheduleService, JobScheduleService>();
        services.TryAddSingleton<IJobUserContext, NullJobUserContext>();
        return services;
    }

    public static IServiceCollection AddJob<T>(this IServiceCollection services)
        where T : class, IJob
    {
        if (services.Any(d => d.ImplementationInstance is JobRegistration r && r.JobType == typeof(T)))
            return services;

        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.AddSingleton(new JobRegistration(typeof(T)) { ArgsType = ExtractArgsType(typeof(T)) });
        services.TryAddTransient<T>();
        return services;
    }

    public static IServiceCollection AddJobMetadata<T>(this IServiceCollection services)
        where T : class, IJob
    {
        if (services.Any(d => d.ImplementationInstance is JobRegistration r && r.JobType == typeof(T)))
            return services;

        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.AddSingleton(new JobRegistration(typeof(T)) { ArgsType = ExtractArgsType(typeof(T)) });
        return services;
    }

    private static Type? ExtractArgsType(Type jobType)
    {
        var current = jobType;
        while (current != null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Job<>))
                return current.GetGenericArguments()[0];
            current = current.BaseType;
        }
        return null;
    }

    private sealed class NullJobUserContext : IJobUserContext
    {
        public string? GetCurrentUserName() => null;
    }
}
