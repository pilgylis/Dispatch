using Dispatch.Core.Abstractions;
using Dispatch.EntityFramework.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.EntityFramework.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDispatchEF(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DispatchDbContext>(opt => opt.UseNpgsql(connectionString));
        services.AddScoped<IJobRepository, EfJobRepository>();
        services.AddScoped<IWorkerHealthRepository, EfWorkerHealthRepository>();
        return services;
    }
}
