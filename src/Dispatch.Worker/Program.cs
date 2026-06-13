using Dispatch.BackgroundJobBase;
using Dispatch.BackgroundJobBase.Extensions;
using Dispatch.Core;
using Dispatch.Core.Extensions;
using Dispatch.EntityFramework.Extensions;
using Dispatch.Jobs;
using Dispatch.RabbitMq.Extensions;
using Dispatch.Worker;

var builder = WebApplication.CreateBuilder(args);

var config = builder.Configuration;
var services = builder.Services;

var pgConn = config.GetConnectionString("asyncjobs")
    ?? "Host=localhost;Database=asyncjobs;Username=postgres;Password=postgres";

services.AddDispatchEF(pgConn);

services.AddRabbitMqJobQueue(opts =>
    opts.ConnectionString = config.GetConnectionString("rabbitmq")
        ?? "amqp://guest:guest@localhost:5672");

services.AddDispatchCore();
services.AddDemoJobs();
services.AddDemoJobsMetadata();

services.AddBackgroundJobBase();
services.Configure<SubscriptionOptions>(o =>
{
    o.Topic = DispatchConstants.WorkerQueue;
});

services.AddHostedService<Worker>();

var app = builder.Build();

await app.RunAsync();
