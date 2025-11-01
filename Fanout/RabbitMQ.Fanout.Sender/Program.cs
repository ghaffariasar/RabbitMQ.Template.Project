using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Shared;

// Create connection to RabbitMQ server
var factory = RabbitMqConfiguration.CreateFactory();

await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Define a Fanout exchange (persistent)
const string exchangeName = "test.fanout.exchange";
await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Fanout, durable: true);


const string queueName = "test.fanout.queue";
await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: string.Empty);

var properties = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };


Console.WriteLine("Enter messages (type 'exit' to quit)");

while (true)
{
    Console.Write("> ");
    var message = Console.ReadLine();

    if (message?.ToLower() == "exit")
        break;

    // Convert message to bytes
    if (message != null)
    {
        var body = Encoding.UTF8.GetBytes(message);

        // Publish message to the direct exchange
        await channel.BasicPublishAsync(
            exchange: exchangeName,
            routingKey: string.Empty, // not used in fanout
            mandatory: false,
            basicProperties: properties,
            body: body
        );
    }

    Console.WriteLine($"📤 Sent '{message}'");
}