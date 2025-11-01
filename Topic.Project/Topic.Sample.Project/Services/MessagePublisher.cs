using System.Text;
using RabbitMQ.Client;
using Topic.Sample.Project.Utils;

namespace Topic.Sample.Project.Services
{
    public class MessagePublisher : IAsyncDisposable
    {
        private const string ExchangeName = "enterprise.topic.exchange";
        private readonly ConnectionFactory _connectionFactory;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private IConnection? _connection;
        private IChannel? _channel;

        public MessagePublisher(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }


        public async Task PublishAsync(string routingKey, string message)
        {
            var policy = PollyPolicies.GetRetryPolicy();

            await policy.ExecuteAsync(async () =>
            {
                var channel = await EnsureChannelAsync();
                var body = Encoding.UTF8.GetBytes(message);

                await channel.BasicPublishAsync(ExchangeName, routingKey, false, basicProperties: new BasicProperties { DeliveryMode = DeliveryModes.Persistent }, body: body);

                Console.WriteLine($"📤 Sent [{routingKey}] → {message}");
            });
        }

        private async Task<IChannel> EnsureChannelAsync()
        {
            if (_channel is not null)
            {
                return _channel;
            }

            await _gate.WaitAsync();
            try
            {
                if (_channel is null)
                {
                    _connection = await _connectionFactory.CreateConnectionAsync();
                    _channel = await _connection.CreateChannelAsync();
                    await _channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Topic, durable: true);
                }
            }
            finally
            {
                _gate.Release();
            }

            return _channel!;
        }

        public async ValueTask DisposeAsync()
        {
            if (_channel is not null)
            {
                await _channel.CloseAsync();
                await _channel.DisposeAsync();
            }

            if (_connection is not null)
            {
                await _connection.CloseAsync();
                await _connection.DisposeAsync();
            }

            _gate.Dispose();
        }
    }
}