using Dispatch.Core.Abstractions;
using Dispatch.Core.Extensions;
using Dispatch.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dispatch.BackgroundJobBase;

public abstract class SubscriptionWorkerBase<TMt>(
    ILogger logger,
    IServiceProvider serviceProvider,
    IOptions<SubscriptionOptions> options) : BackgroundService where TMt : class
{
    protected readonly IServiceProvider serviceProvider = serviceProvider;
    private readonly SubscriptionOptions _options = options.Value;
    private IDisposable? _subscription;
    private int _tickCounter;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using (var scope = serviceProvider.CreateScope())
            await OnStart(scope.ServiceProvider);

        StartSubscription(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            HealthCheckTick(stoppingToken);
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _subscription?.Dispose();
        return base.StopAsync(cancellationToken);
    }

    private void StartSubscription(CancellationToken stoppingToken)
    {
        var topic = _options.Topic;
        if (string.IsNullOrEmpty(topic))
            throw new BellightWorkerException("Topic must not be empty.");

        var subscriber = serviceProvider.GetRequiredService<IJobSubscriber>();

        logger.LogDebug("Subscribing {Topic}...", topic);
        _subscription = subscriber.Subscribe(topic, message => OnMessageReceived(message, stoppingToken));
    }

    protected virtual void HealthCheckTick(CancellationToken ct)
    {
        var workerState = serviceProvider.GetService<WorkerState>();
        if (workerState is null) return;

        workerState.LastExecution = DateTime.UtcNow;

        if (++_tickCounter % 10 != 0) return;

        var workerId = string.IsNullOrEmpty(_options.InstanceName)
            ? Environment.MachineName : _options.InstanceName;
        var now = DateTime.UtcNow;

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var healthRepo = scope.ServiceProvider.GetRequiredService<IWorkerHealthRepository>();
                var notifiers = scope.ServiceProvider.GetServices<IWorkerHealthNotifier>();
                await healthRepo.UpsertAsync(new WorkerHealthRecord
                {
                    WorkerId = workerId,
                    IsRunning = workerState.IsRunning,
                    LastExecution = workerState.LastExecution,
                    LastMessageReceived = workerState.LastMessageReceived,
                    Timestamp = now,
                    ServiceType = _options.Topic
                }, ct);
                foreach (var n in notifiers)
                    await n.WorkerHealthUpdateAsync(workerId, workerState.IsRunning,
                        workerState.LastExecution, workerState.LastMessageReceived, now, _options.Topic);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Health tick failed for {WorkerId}", workerId);
            }
        }, ct);
    }

    private async Task OnMessageReceived(string message, CancellationToken stoppingToken)
    {
        try
        {
            logger.LogDebug("Received message: {TopicMessage}", message);

            var workerState = serviceProvider.GetService<WorkerState>();
            if (workerState != null) workerState.LastMessageReceived = DateTime.UtcNow;

            var typedMessage = message.DeserializeJson<TMt>();
            if (typedMessage == null)
            {
                logger.LogError("Could not deserialise message into {TypeName}", typeof(TMt).Name);
                return;
            }

            using var scope = serviceProvider.CreateScope();
            await HandleMessage(typedMessage, scope.ServiceProvider, stoppingToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing message: {ErrorMessage}", ex.Message);
        }
    }

    protected virtual Task HandleMessage(TMt message, IServiceProvider scopedProvider, CancellationToken stoppingToken)
        => Task.CompletedTask;

    protected virtual Task OnStart(IServiceProvider scopedProvider)
        => Task.CompletedTask;
}
