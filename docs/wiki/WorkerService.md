# Worker Service Deep Dive

The `Topic.Sample.Project` worker demonstrates a resilient, topic-based integration pipeline. This page walks through its architecture and the reasoning behind key implementation choices.

## High-level flow
1. Host starts with `Host.CreateDefaultBuilder` and loads configuration from `appsettings.json` + environment variables.
2. Services registered:
   - `AppDbContext` using EF Core InMemory for quick experimentation.
   - `RabbitMqListener` as a hosted background service.
   - `MessagePublisher` as a lazy singleton for outbound events.
3. Startup seeds sample data and publishes three demo messages through the publisher.
4. `RabbitMqListener` consumes messages from `enterprise.topic.exchange`, stores them, and acknowledges explicitly.

## Key components

### Shared connection factory
The worker calls `RabbitMqConfiguration.CreateFactory()` with environment-aware options, ensuring channel creation and disposal are consistent across the solution.

### `RabbitMqListener`
- Injects `ConnectionFactory`, so configuration lives in one place.
- Creates durable queue `enterprise.logs.queue` bound to the topic pattern `logs.*`.
- Uses `AsyncEventingBasicConsumer` to offload message processing to async handlers.
- Acknowledges messages manually **after** a successful persistence attempt.
- Calls `PollyPolicies.GetRetryPolicy()` to wrap database writes in exponential backoff retries.
- Keeps the background service alive via `Task.Delay(Timeout.Infinite, stoppingToken)` until cancellation.
- Cleans up consumer, channel, and connection in `StopAsync`, preventing socket leaks during shutdown.

### `MessagePublisher`
- Lazily initialises a connection + channel on first publish, guarded by a `SemaphoreSlim` for thread-safety.
- Declares the topic exchange before sending to guarantee idempotent provisioning.
- Publishes messages as persistent (`DeliveryMode = 2`) and logs every routed event.
- Implements `IAsyncDisposable` to close channel and connection when the host shuts down.

### Persistence
- EF Core InMemory keeps the sample lightweight; you can switch to another provider by updating `AddDbContext` in `Program.cs`.
- `SeedData.InitializeAsync` runs once, storing initial records if the set is empty. This keeps startup idempotent.
- Stored entities include a `CreatedAt` timestamp (`DateTime.UtcNow`) for tracking ingestion time.

## Extending the worker
- **Add tracing**: integrate `OpenTelemetry` to trace message processing and database calls.
- **Persist to SQL**: swap to SQL Server or PostgreSQL by adding the relevant EF Core provider and connection string.
- **Dead-letter queue**: configure an additional queue with dead-letter bindings for messages that exhaust retries.
- **Health checks**: expose `IHealthCheck` implementations for RabbitMQ connectivity and pending message counts.

## Operational tips
- Run `dotnet run --project Topic.Project/Topic.Sample.Project` with the RabbitMQ broker active; the worker logs startup actions and incoming messages.
- Adjust log verbosity via `appsettings.Development.json` to inspect EF Core and Polly behaviour.
- Set `RABBITMQ__HOSTNAME` etc. to test against remote brokers without editing the JSON files.

