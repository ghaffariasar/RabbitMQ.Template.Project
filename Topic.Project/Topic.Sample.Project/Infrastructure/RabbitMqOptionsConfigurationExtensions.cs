using Microsoft.Extensions.Configuration;
using RabbitMQ.Shared;

namespace Topic.Sample.Project.Infrastructure;

internal static class RabbitMqOptionsConfigurationExtensions
{
    private const string SectionName = "RabbitMq";

    public static RabbitMqOptions FromConfiguration(IConfiguration configuration)
    {
        var defaults = RabbitMqOptions.FromEnvironment();
        var section = configuration.GetSection(SectionName);

        var host = section.GetValue<string?>(nameof(RabbitMqOptions.HostName)) ?? defaults.HostName;
        var user = section.GetValue<string?>(nameof(RabbitMqOptions.UserName)) ?? defaults.UserName;
        var password = section.GetValue<string?>(nameof(RabbitMqOptions.Password)) ?? defaults.Password;
        var port = section.GetValue<int?>(nameof(RabbitMqOptions.Port)) ?? defaults.Port;

        return defaults with
        {
            HostName = host,
            UserName = user,
            Password = password,
            Port = port
        };
    }
}

