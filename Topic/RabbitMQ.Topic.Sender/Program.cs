using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Shared;

// Create connection to RabbitMQ server
var factory = RabbitMqConfiguration.CreateFactory();

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Define a Topic exchange (persistent)
const string exchangeName = "test.topic.exchange";
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Topic, durable: true);

// Persistent message
var props = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };

Console.WriteLine("Enter message (type 'exit' to quit)");
Console.WriteLine("Example routing keys: logs.info, logs.error, system.warning");

while (true)
{
    Console.Write("\nRoutingKey > ");

    var routingKey = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(routingKey) || routingKey.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    Console.Write("Message > ");
    var message = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(message)) 
        continue;

    var body = Encoding.UTF8.GetBytes(message);

    await channel.BasicPublishAsync(
        exchange: exchangeName,
        routingKey: routingKey,
        mandatory: false,
        basicProperties: props,
        body: body
    );

    Console.WriteLine($"📤 Sent '{message}' to route '{routingKey}'");
}