using Dispatch.Core.Abstractions;
using Dispatch.Core.Builders;
using Dispatch.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dispatch.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDispatchCore(this IServiceCollection services,
        Action<IDispatchBuilder>? configure = null)
    {
        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.TryAddTransient<IJobDispatcher, JobDispatcher>();
        services.TryAddTransient<IJobScheduleService, JobScheduleService>();
        services.TryAddSingleton<IJobUserContext, NullJobUserContext>();

        configure?.Invoke(new DispatchBuilder(services));

        return services;
    }

    public static IServiceCollection AddJob<TJob, TArgs>(this IServiceCollection services)
        where TJob : class, IJob<TArgs>
    {
        if (services.Any(d => d.ImplementationInstance is JobRegistration r && r.JobType == typeof(TJob)))
            return services;

        var invokerType = typeof(JobInvoker<,>).MakeGenericType(typeof(TJob), typeof(TArgs));
        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.AddSingleton(new JobRegistration(typeof(TJob))
        {
            ArgsType = typeof(TArgs) == typeof(NoArgs) ? null : typeof(TArgs),
            InvokerType = invokerType
        });
        services.TryAddTransient<TJob>();
        services.TryAddTransient(invokerType);
        return services;
    }

    public static IServiceCollection AddJobMetadata<TJob, TArgs>(this IServiceCollection services)
        where TJob : class, IJob<TArgs>
    {
        if (services.Any(d => d.ImplementationInstance is JobRegistration r && r.JobType == typeof(TJob)))
            return services;

        var invokerType = typeof(JobInvoker<,>).MakeGenericType(typeof(TJob), typeof(TArgs));
        services.TryAddSingleton<IJobMetadataRegistry, JobMetadataRegistry>();
        services.AddSingleton(new JobRegistration(typeof(TJob))
        {
            ArgsType = typeof(TArgs) == typeof(NoArgs) ? null : typeof(TArgs),
            InvokerType = invokerType
        });
        return services;
    }

    // Legacy overloads for jobs that implement IJob directly (raw JSON handling).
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
        var iface = jobType.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IJob<>));
        return iface?.GetGenericArguments()[0];
    }

    private sealed class NullJobUserContext : IJobUserContext
    {
        public string? GetCurrentUserName() => null;
    }
}
