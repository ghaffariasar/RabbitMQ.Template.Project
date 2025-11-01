using RabbitMQ.Client;

namespace RabbitMQ.Shared;

public sealed record RabbitMqOptions
{
    public string HostName { get; init; } = "localhost";
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public int Port { get; init; } = AmqpTcpEndpoint.UseDefaultPort;

    public static RabbitMqOptions FromEnvironment()
    {
        var host = ReadEnvironmentVariable("RABBITMQ__HOSTNAME") ?? "localhost";
        var user = ReadEnvironmentVariable("RABBITMQ__USERNAME") ?? "guest";
        var pass = ReadEnvironmentVariable("RABBITMQ__PASSWORD") ?? "guest";
        var portValue = ReadEnvironmentVariable("RABBITMQ__PORT");

        return portValue is not null && int.TryParse(portValue, out var parsedPort)
            ? new RabbitMqOptions { HostName = host, UserName = user, Password = pass, Port = parsedPort }
            : new RabbitMqOptions { HostName = host, UserName = user, Password = pass };
    }

    private static string? ReadEnvironmentVariable(string key) => Environment.GetEnvironmentVariable(key);
}

public static class RabbitMqConfiguration
{
    public static ConnectionFactory CreateFactory(RabbitMqOptions? options = null)
    {
        var resolved = options ?? RabbitMqOptions.FromEnvironment();

        return new ConnectionFactory
        {
            HostName = resolved.HostName,
            UserName = resolved.UserName,
            Password = resolved.Password,
            Port = resolved.Port
        };
    }
}

