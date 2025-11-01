using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Shared;
using System.Text;


// Connection settings
var factory = RabbitMqConfiguration.CreateFactory();

await using var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();

// Declare the same exchange (must match)
const string exchangeName = "test.fanout.exchange";
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Fanout, durable: true);

// Create a unique queue for each consumer (non-durable, auto-delete)
var queueName = await channel.QueueDeclareAsync(queue: "test.fanout.queue", durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(queue: queueName.QueueName, exchange: exchangeName, routingKey: string.Empty);

Console.WriteLine($"📥 Waiting for broadcasts on {queueName.QueueName}...");

// Create consumer
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync +=  async (model, ea) =>
{
    var message = Encoding.UTF8.GetString(ea.Body.ToArray());
    Console.WriteLine($"✅ Received broadcast: {message}");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

// Start consuming
await channel.BasicConsumeAsync(queue: queueName.QueueName, autoAck: false, consumer: consumer);

Console.WriteLine("Press [Enter] to exit.");
Console.ReadLine();