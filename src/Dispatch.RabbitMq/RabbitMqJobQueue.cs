using System.Text;
using System.Text.Json;
using Dispatch.Core.Abstractions;
using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Dispatch.RabbitMq;

public class RabbitMqJobQueue : IJobQueue, IJobSubscriber, IDisposable
{
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqJobQueue> _logger;
    private IConnection? _connection;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public RabbitMqJobQueue(IOptions<RabbitMqOptions> options, ILogger<RabbitMqJobQueue> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct = default)
    {
        if (_connection is { IsOpen: true }) return _connection;

        await _lock.WaitAsync(ct);
        try
        {
            if (_connection is { IsOpen: true }) return _connection;
            var factory = new ConnectionFactory { Uri = new Uri(_options.ConnectionString) };
            _connection = await factory.CreateConnectionAsync(ct);
            _logger.LogInformation("RabbitMQ connection established.");
            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task PublishAsync(JobDefinition job, string queueName, CancellationToken ct = default)
    {
        var conn = await GetConnectionAsync(ct);
        await using var channel = await conn.CreateChannelAsync(cancellationToken: ct);
        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(job, _jsonOpts));
        var props = new BasicProperties { Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: queueName, mandatory: false,
            basicProperties: props, body: body, cancellationToken: ct);
        _logger.LogDebug("Published job {JobId} to queue {Queue}", job.Id, queueName);
    }

    public IDisposable Subscribe(string queueName, Func<string, Task> handler) =>
        SubscribeAsync(queueName, handler).GetAwaiter().GetResult();

    private async Task<IDisposable> SubscribeAsync(string queueName, Func<string, Task> handler)
    {
        var conn = await GetConnectionAsync();
        var channel = await conn.CreateChannelAsync();

        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var message = Encoding.UTF8.GetString(ea.Body.ToArray());
                await handler(message);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling message on queue {Queue}", queueName);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        var consumerTag = await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer);

        _logger.LogInformation("Subscribed to queue {Queue} with tag {Tag}", queueName, consumerTag);
        return new ChannelSubscription(channel, consumerTag, _logger);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _connection?.Dispose(); } catch { }
        _lock.Dispose();
    }

    private sealed class ChannelSubscription : IDisposable
    {
        private readonly IChannel _channel;
        private readonly string _consumerTag;
        private readonly ILogger _logger;

        public ChannelSubscription(IChannel channel, string consumerTag, ILogger logger)
        {
            _channel = channel;
            _consumerTag = consumerTag;
            _logger = logger;
        }

        public void Dispose()
        {
            try { _channel.BasicCancelAsync(_consumerTag).GetAwaiter().GetResult(); } catch { }
            try { _channel.CloseAsync().GetAwaiter().GetResult(); } catch { }
            try { (_channel as IDisposable)?.Dispose(); } catch { }
        }
    }
}
