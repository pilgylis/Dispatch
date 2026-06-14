using Dispatch.BackgroundJobBase;
using Dispatch.BackgroundJobBase.Extensions;
using Dispatch.Core;
using Dispatch.Core.Extensions;
using Dispatch.EntityFramework.Extensions;
using Microsoft.EntityFrameworkCore;
using Dispatch.Jobs;
using Dispatch.QuartzProvider.Extensions;
using Dispatch.RabbitMq.Extensions;
using Dispatch.Scheduler;
using Dispatch.Scheduler.Actions;

var builder = WebApplication.CreateBuilder(args);

var config = builder.Configuration;
var services = builder.Services;

services.AddQuartzJobScheduler();
services.AddDispatchCore(cfg =>
{
    cfg.AddPersistence()
        .UseEntityFramework(opt => opt.UseNpgsql(config.GetConnectionString("asyncjobs")
            ?? "Host=localhost;Database=asyncjobs;Username=postgres;Password=postgres"));
    cfg.AddMessaging()
        .UseRabbitMq(config.GetConnectionString("rabbitmq")
            ?? "amqp://guest:guest@localhost:5672");
});
services.AddDemoJobs();
services.AddDemoJobsMetadata();

services.AddBackgroundJobBase();
services.Configure<SubscriptionOptions>(o =>
{
    o.Topic = DispatchConstants.SchedulerQueue;
    o.InstanceName = "scheduler";
});

services.AddScoped<AddSchedulingJobAction>();
services.AddScoped<DeleteSchedulingJobAction>();
services.AddScoped<UpdateSchedulingJobAction>();

services.AddHostedService<Scheduler>();

var app = builder.Build();

await app.RunAsync();
