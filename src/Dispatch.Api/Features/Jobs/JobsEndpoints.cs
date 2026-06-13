using System.Text.Json;
using Dispatch.Core;
using Dispatch.Core.Exceptions;

namespace Dispatch.Api.Features.Jobs;

public static class JobsEndpoints
{
    public static IEndpointRouteBuilder MapJobsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/jobs");

        group.MapGet("", (IJobMetadataRegistry registry) => registry.GetAllMetadata());

        group.MapGet("/schemas", (IJobMetadataRegistry registry) =>
            registry.GetAllMetadata().ToDictionary(
                m => m.Name,
                m => m.ArgsSchema != null
                    ? (JsonElement?)JsonSerializer.Deserialize<JsonElement>(m.ArgsSchema)
                    : null));

        group.MapPost("", async (CreateJobRequest req, IJobDispatcher dispatcher, ILoggerFactory lf) =>
        {
            var logger = lf.CreateLogger("JobsEndpoints");
            try
            {
                var id = await dispatcher.DispatchAsync(req.JobKey, req.ArgsJson, req.RetriesOnFailure);
                return string.IsNullOrEmpty(id) ? Results.BadRequest() : Results.Ok(new { id });
            }
            catch (JobArgsValidationException ex)
            {
                return Results.ValidationProblem(
                    ex.Errors.GroupBy(e => e.Field).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to dispatch job {JobKey}", req.JobKey);
                return Results.Problem(detail: ex.Message, title: "Error dispatching job");
            }
        });

        group.MapGet("/executions", async (string status, GetJobExecutionsHandler handler, CancellationToken ct) =>
            await handler.Handle(status, ct));

        group.MapGet("/workers", async (GetWorkersHandler handler, CancellationToken ct) =>
            await handler.Handle(ct));

        group.MapPost("/scheduled", async (CreateScheduledJobRequest req, CreateScheduledJobHandler handler, ILoggerFactory lf, CancellationToken ct) =>
        {
            try
            {
                var id = await handler.Handle(req, ct);
                return string.IsNullOrEmpty(id) ? Results.BadRequest() : Results.Ok(new { id });
            }
            catch (JobArgsValidationException ex)
            {
                return Results.ValidationProblem(
                    ex.Errors.GroupBy(e => e.Field).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));
            }
            catch (Exception ex)
            {
                lf.CreateLogger("JobsEndpoints").LogError(ex, "Failed to create scheduled job");
                return Results.Problem(detail: ex.Message, title: "Error creating scheduled job");
            }
        });

        group.MapPost("/recurring", async (CreateRecurringJobRequest req, CreateRecurringJobHandler handler, ILoggerFactory lf, CancellationToken ct) =>
        {
            try
            {
                var id = await handler.Handle(req, ct);
                return string.IsNullOrEmpty(id) ? Results.BadRequest() : Results.Ok(new { id });
            }
            catch (JobArgsValidationException ex)
            {
                return Results.ValidationProblem(
                    ex.Errors.GroupBy(e => e.Field).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));
            }
            catch (Exception ex)
            {
                lf.CreateLogger("JobsEndpoints").LogError(ex, "Failed to create recurring job");
                return Results.Problem(detail: ex.Message, title: "Error creating recurring job");
            }
        });

        return app;
    }
}
