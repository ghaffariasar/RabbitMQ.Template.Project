using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Shared;

// Create connection to RabbitMQ server
var factory = RabbitMqConfiguration.CreateFactory();

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Define a Direct exchange (persistent)
const string exchangeName = "test.direct.exchange";
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Direct, durable: true);


var properties = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };


// Define routing keys
string[] routingKeys = { "info", "warning", "error" };

Console.WriteLine("Enter messages (type 'exit' to quit)");

while (true)
{
    Console.Write("> ");
    var message = Console.ReadLine();

    if (message?.ToLower() == "exit")
        break;

    Console.Write("Routing Key (info/warning/error): ");
    var key = Console.ReadLine()?.ToLower();

    if (string.IsNullOrWhiteSpace(key) || !Array.Exists(routingKeys, r => r == key))
    {
        Console.WriteLine("❌ Invalid routing key. Try again.");
        continue;
    }

    // Convert message to bytes
    if (message != null)
    {
        var body = Encoding.UTF8.GetBytes(message);

        // Publish message to the direct exchange
        await channel.BasicPublishAsync(
            exchange: exchangeName,
            routingKey: key,
            mandatory: false,
            basicProperties: properties,
            body: body
        );
    }

    Console.WriteLine($"📤 Sent '{message}' with key '{key}'");
}
