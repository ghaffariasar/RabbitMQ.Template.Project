using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Shared;

// Create connection
var factory = RabbitMqConfiguration.CreateFactory();

// Do NOT use await using here
var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();

const string exchangeName = "test.direct.exchange";
const string queueName = "queue.logs";

// Declare exchange & queue
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Direct, durable: true);
await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false);

await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: "info");
await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: "warning");
await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: "error");

Console.WriteLine("📥 Waiting for messages...");

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (model, ea) =>
{
    var body = ea.Body.ToArray();
    var message = Encoding.UTF8.GetString(body);
    var routingKey = ea.RoutingKey;

    Console.WriteLine($"✅ Received [{routingKey}] → {message}");

    await channel.BasicAckAsync(ea.DeliveryTag, false);
};

// Consume messages
await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer);

Console.WriteLine("Press [Enter] to exit.");
Console.ReadLine();

// Gracefully close when done
await channel.CloseAsync();
await connection.CloseAsync();