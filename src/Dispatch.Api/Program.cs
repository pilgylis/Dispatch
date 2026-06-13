using Dispatch.Api.Features.Jobs;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Extensions;
using Dispatch.EntityFramework;
using Dispatch.EntityFramework.Extensions;
using Dispatch.Jobs;
using Dispatch.RabbitMq.Extensions;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;
var config = builder.Configuration;

// EF Core + PostgreSQL
var pgConn = config.GetConnectionString("asyncjobs")
    ?? "Host=localhost;Database=asyncjobs;Username=postgres;Password=postgres";
services.AddDispatchEF(pgConn);

// RabbitMQ
services.AddRabbitMqJobQueue(opts =>
    opts.ConnectionString = config.GetConnectionString("rabbitmq")
        ?? "amqp://guest:guest@localhost:5672");

// Core services
services.AddDispatchCore();
services.AddDemoJobsMetadata();

// API-specific job user context (replaces default NullJobUserContext)
services.AddHttpContextAccessor();
services.AddSingleton<IJobUserContext, HttpContextJobUserContext>();

// Handlers
services.AddScoped<GetJobExecutionsHandler>();
services.AddScoped<GetWorkersHandler>();
services.AddScoped<CreateScheduledJobHandler>();
services.AddScoped<CreateRecurringJobHandler>();

// CORS for Angular dev server
services.AddCors(opt => opt.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Apply EF migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DispatchDbContext>();
    await db.Database.MigrateAsync();
}

app.UseCors();
app.MapJobsEndpoints();

await app.RunAsync();
