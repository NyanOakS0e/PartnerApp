
using System.Text;
using System.Text.Json;
using Eagle.Api.Messaging.Configuration;
using Eagle.Api.Messaging.Interfaces;
using Eagle.Contracts.Events;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Eagle.Api.Messaging.Services;

public class RabbitMqPublisher : IOrderEventPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private IConnection? _connection; // TCP connection between Eagle.Api and RabbitMQ broker
    private IChannel? _channel; // Logical communication channel used for RabbitMQ operations
    private readonly SemaphoreSlim _channelLock = new(1, 1);
    private const string ExchangeName = "eagle.orders.exchange";
    private const string RoutingKey = "order.created";

    private const string QueueName = "eagle.orders.created.queue";

    public RabbitMqPublisher( IOptions<RabbitMqOptions> options, ILogger<RabbitMqPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    #region PublishAsync
    public async Task PublishAsync( OrderCreatedEvent message, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await _channelLock.WaitAsync(cancellationToken);

        try
        {
            var json = JsonSerializer.Serialize(message);

            var body = Encoding.UTF8.GetBytes(json);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent
            };

            await _channel!.BasicPublishAsync(
                exchange: ExchangeName,
                routingKey: RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Published OrderCreated event. EventId: {EventId}, OrderId: {OrderId}",
                message.EventId,
                message.OrderId);
        }
        finally
        {
            _channelLock.Release();
        }
    }
    #endregion

    #region EnsureInitializedAsync
    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        await _channelLock.WaitAsync(cancellationToken);

        try
        {
            if (_connection == null || !_connection.IsOpen)
            {
                var factory = new ConnectionFactory
                {
                    HostName = _options.Host,
                    Port = _options.Port,
                    UserName = _options.Username,
                    Password = _options.Password,

                    AutomaticRecoveryEnabled = true,
                    TopologyRecoveryEnabled = true,

                    ClientProvidedName = "Eagle.Api.Publisher"
                };

                _connection = await factory.CreateConnectionAsync(cancellationToken);

                _logger.LogInformation(
                    "Connected to RabbitMQ.");
            }

            if (_channel == null || !_channel.IsOpen)
            {
                _channel = await _connection.CreateChannelAsync( cancellationToken: cancellationToken );

                await _channel.ExchangeDeclareAsync(
                    exchange: ExchangeName,
                    type: ExchangeType.Direct,
                    durable: true,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: cancellationToken);

                _logger.LogInformation(
                    "RabbitMQ exchange declared: {ExchangeName}",
                    ExchangeName);

                await _channel.QueueDeclareAsync(
                    queue: QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: cancellationToken);
                   
                await _channel.QueueBindAsync(
                    queue: QueueName,
                    exchange: ExchangeName,
                    routingKey: RoutingKey,
                    arguments: null,
                    cancellationToken: cancellationToken);


            }
        }
        finally
        {
            _channelLock.Release();
        }
    }
    #endregion

    #region DisposeAsync

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }

        _channelLock.Dispose();
    }
    #endregion
}
