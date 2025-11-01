using Microsoft.EntityFrameworkCore;
using RabbitMQ.Shared;
using Topic.Sample.Project.Data;
using Topic.Sample.Project.Infrastructure;
using Topic.Sample.Project.Services;


var builder = Host.CreateDefaultBuilder(args);


builder.ConfigureServices((context, services) =>
{
    var rabbitOptions = RabbitMqOptionsConfigurationExtensions.FromConfiguration(context.Configuration);

    services.AddSingleton(rabbitOptions);
    services.AddSingleton(sp => RabbitMqConfiguration.CreateFactory(sp.GetRequiredService<RabbitMqOptions>()));

    services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("LogsDb"));
    services.AddHostedService<RabbitMqListener>();

    services.AddSingleton<MessagePublisher>();
});


var app = builder.Build();

// Seed test data
await using var scope = app.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await SeedData.InitializeAsync(db);



// Publish a few demo messages
var publisher = app.Services.GetRequiredService<MessagePublisher>();
await publisher.PublishAsync("logs.info", "App started successfully");
await publisher.PublishAsync("logs.error", "Something went wrong");
await publisher.PublishAsync("logs.warning", "Memory usage high");




await app.RunAsync();


