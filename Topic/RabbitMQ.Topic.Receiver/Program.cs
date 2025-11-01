using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Shared;
using System.Text;

// Connection
var factory = RabbitMqConfiguration.CreateFactory();

await using var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();

// Declare the same Topic exchange
const string exchangeName = "test.topic.exchange";
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Topic, durable: true);

// Each consumer gets its own queue (durable queue so it survives restarts)
var queueName = "test.topic.queue";
await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false);

// Bind queue to specific topic patterns
await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: "logs.*");
await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: "system.#");

Console.WriteLine($"📥 Waiting for topic messages on {queueName}...");
Console.WriteLine("Bound to: logs.* , system.#");

// Create consumer
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    var body = ea.Body.ToArray();
    var message = Encoding.UTF8.GetString(body);
    Console.WriteLine($"✅ Received [{ea.RoutingKey}] → {message}");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

// Consume manually (ack)
await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer);

Console.WriteLine("Press [Enter] to exit.");
Console.ReadLine();