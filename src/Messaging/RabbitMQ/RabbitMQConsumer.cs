using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Messaging.RabbitMQ;

public sealed class RabbitMQConsumer : IEventConsumer
{
    private readonly ConnectionFactory _factory;
    private IConnection? _connection;
    private IChannel? _channel;
    private string? _queue;
    private AsyncEventingBasicConsumer? _consumer;
    private string? _consumerTag;
    private TaskCompletionSource? _consumerStopped;
    public bool IsReady =>
        _consumer?.IsRunning == true &&
        _connection?.IsOpen == true &&
        _channel?.IsOpen == true;

    public RabbitMQConsumer(string host, string user, string pass, int port = 5672)
    {
        _factory = new ConnectionFactory
        {
            HostName = host,
            UserName = user,
            Password = pass,
            Port = port,
            AutomaticRecoveryEnabled = true,
            ConsumerDispatchConcurrency = 1
        };
    }

    public async Task SubscribeAsync(string queue, string exchange, CancellationToken ct)
    {
        _connection = await _factory.CreateConnectionAsync(ct);
        _channel = await _connection.CreateChannelAsync();

        // Declare the fanout exchange
        await _channel.ExchangeDeclareAsync(exchange, ExchangeType.Fanout, durable: true, autoDelete: false);

        // Declare and bind the queue
        await _channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
        await _channel.QueueBindAsync(queue, exchange, "");

        _queue = queue;
    }

    public async Task RunAsync(Func<MessageDelivery, CancellationToken, Task<bool>> handler, CancellationToken ct)
    {
        // Limit each consumer to one unacknowledged message at a time
        await _channel!.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

        _consumer = new AsyncEventingBasicConsumer(_channel!);
        
        _consumerStopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _consumer.ReceivedAsync += async (_, ea) =>
        {
            var delivery = new MessageDelivery(ea.Body, ea.Redelivered);
            var ok = await handler(delivery, ct);
            if (ok) await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
            else await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, ct);
        };

        // Signal completion when the consumer is unregistered
        _consumer.UnregisteredAsync += (_, _) =>
        {
            _consumerStopped.TrySetResult();
            return Task.CompletedTask;
        };

        // Use manual ack since handler returns true or false
        _consumerTag = await _channel!.BasicConsumeAsync(_queue!, autoAck: false, _consumer, ct);
        await Task.Delay(Timeout.Infinite, ct);
    }

    public async Task StopAsync(CancellationToken ct)
    {
        // Cancel the consumer subscription
        if (_channel?.IsOpen == true && _consumerTag is not null)
        {
            await _channel.BasicCancelAsync(_consumerTag, cancellationToken: ct);

            // Wait for ongoing message processing and acknowledgement
            if (_consumerStopped is not null) await _consumerStopped.Task.WaitAsync(ct);
        }

        // Dispose of the channel and connection
        await DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null) await _channel.DisposeAsync();
        if (_connection != null) await _connection.DisposeAsync();
    }
}