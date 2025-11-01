using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using Topic.Sample.Project.Data;
using Topic.Sample.Project.Data.Entities;
using Topic.Sample.Project.Utils;

namespace Topic.Sample.Project.Services
{
    public class RabbitMqListener : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<RabbitMqListener> _logger;
        private readonly ConnectionFactory _connectionFactory;
        private IConnection? _connection;
        private IChannel? _channel;
        private string? _consumerTag;
        private const string ExchangeName = "enterprise.topic.exchange";
        private const string QueueName = "enterprise.logs.queue";

        public RabbitMqListener(IServiceProvider services, ILogger<RabbitMqListener> logger, ConnectionFactory connectionFactory)
        {
            _services = services;
            _logger = logger;
            _connectionFactory = connectionFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await _channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: stoppingToken);

            await _channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await _channel.QueueBindAsync(QueueName, ExchangeName, routingKey: "logs.*", cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                var message = Encoding.UTF8.GetString(ea.Body.ToArray());
                var routingKey = ea.RoutingKey;

                _logger.LogInformation("✅ Received {key}: {msg}", routingKey, message);

                var policy = PollyPolicies.GetRetryPolicy();
                await policy.ExecuteAsync(async () =>
                {
                    using var scope = _services.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    db.Logs.Add(new LogEntry { Level = routingKey, Message = message });

                    await db.SaveChangesAsync(stoppingToken);
                });

                await _channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            };

            _consumerTag = await _channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

            _logger.LogInformation("🎧 RabbitMQ Listener started...");

            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected during shutdown
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_channel != null && _consumerTag is not null)
            {
                try
                {
                    await _channel.BasicCancelAsync(_consumerTag, cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to cancel consumer cleanly");
                }
            }

            if (_channel != null)
            {
                await _channel.CloseAsync(cancellationToken: cancellationToken);
                await _channel.DisposeAsync();
            }

            if (_connection != null)
            {
                await _connection.CloseAsync(cancellationToken);
                await _connection.DisposeAsync();
            }

            await base.StopAsync(cancellationToken);
        }
    }
}
