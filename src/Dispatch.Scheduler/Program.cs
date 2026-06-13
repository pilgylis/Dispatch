using Dispatch.BackgroundJobBase;
using Dispatch.BackgroundJobBase.Extensions;
using Dispatch.Core;
using Dispatch.Core.Extensions;
using Dispatch.EntityFramework.Extensions;
using Dispatch.Jobs;
using Dispatch.Quartz.Extensions;
using Dispatch.RabbitMq.Extensions;
using Dispatch.Scheduler;
using Dispatch.Scheduler.Actions;

var builder = WebApplication.CreateBuilder(args);

var config = builder.Configuration;
var services = builder.Services;

var pgConn = config.GetConnectionString("asyncjobs")
    ?? "Host=localhost;Database=asyncjobs;Username=postgres;Password=postgres";

services.AddDispatchEF(pgConn);

services.AddRabbitMqJobQueue(opts =>
    opts.ConnectionString = config.GetConnectionString("rabbitmq")
        ?? "amqp://guest:guest@localhost:5672");

services.AddQuartzJobScheduler();
services.AddDispatchCore();
services.AddDemoJobs();
services.AddDemoJobsMetadata();

services.AddBackgroundJobBase();
services.Configure<SubscriptionOptions>(o =>
{
    o.Topic = DispatchConstants.SchedulerQueue;
});

services.AddScoped<AddSchedulingJobAction>();
services.AddScoped<DeleteSchedulingJobAction>();
services.AddScoped<UpdateSchedulingJobAction>();

services.AddHostedService<Scheduler>();

var app = builder.Build();

await app.RunAsync();
