using Dispatch.Core.Abstractions;
using Dispatch.Core.Builders;
using Dispatch.EntityFramework.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dispatch.EntityFramework.Extensions;

public static class ServiceCollectionExtensions
{
    public static IDispatchPersistenceBuilder UseEntityFramework(this IDispatchPersistenceBuilder builder, Action<DbContextOptionsBuilder> configure)
    {
        builder.Services.AddDbContext<DispatchDbContext>(configure);
        builder.Services.AddScoped<IJobRepository, EfJobRepository>();
        builder.Services.AddScoped<IWorkerHealthRepository, EfWorkerHealthRepository>();
        return builder;
    }
}
