using Dispatch.BackgroundJobBase;
using Dispatch.BackgroundJobBase.Extensions;
using Dispatch.Core;
using Dispatch.Core.Extensions;
using Dispatch.EntityFramework.Extensions;
using Microsoft.EntityFrameworkCore;
using Dispatch.Jobs;
using Dispatch.RabbitMq.Extensions;
using Dispatch.Worker;

var builder = WebApplication.CreateBuilder(args);

var config = builder.Configuration;
var services = builder.Services;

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
    o.Topic = DispatchConstants.WorkerQueue;
    o.InstanceName = "worker1"; // You can run multiple worker instances by giving them different instance names
});

services.AddHostedService<Worker>();

var app = builder.Build();

await app.RunAsync();
