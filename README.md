# RabbitMQ Template Project

Production-ready samples that demonstrate RabbitMQ messaging patterns in .NET 9.0. The solution is organised around three exchange types (Direct, Fanout, Topic) and an end-to-end background worker that persists messages with EF Core InMemory and applies Polly retry policies.

## Highlights
- Opinionated configuration: shared `RabbitMqConfiguration` centralises host, credentials, and port handling across all projects.
- Durable messaging defaults: exchanges, queues, and message properties are set to persist by default.
- Manual acknowledgements & retries: receivers acknowledge messages explicitly, and the worker uses Polly for resilient database writes.
- EF Core InMemory integration: the worker service materialises incoming events and seeds baseline data for quick testing.

## Solution Layout

| Project | Purpose |
| --- | --- |
| `Direct/RabbitMQ.Direct.Sender` | CLI producer targeting a Direct exchange. |
| `Direct/RabbitMQ.Direct.Receiver` | Console consumer binding three routing keys on the Direct exchange. |
| `Fanout/RabbitMQ.Fanout.Sender` | Broadcast publisher for the Fanout exchange. |
| `Fanout/RabbitMQ.Fanout.Receiver` | Fanout consumer subscribing to broadcast messages. |
| `Topic/RabbitMQ.Topic.Sender` | Publisher that accepts arbitrary topic routing keys. |
| `Topic/RabbitMQ.Topic.Receiver` | Consumer subscribing to wildcard topic bindings. |
| `Topic.Project/Topic.Sample.Project` | Worker service hosting the RabbitMQ listener, EF Core context, and resilient publisher. |

## Prerequisites
- [.NET SDK 9.0](https://dotnet.microsoft.com/download/dotnet/9.0)
- RabbitMQ server (local installation or container). The defaults expect a broker on `localhost:5672` with `guest/guest` credentials.

## Configuration

Connection details can be supplied via environment variables (preferred for console samples) or `appsettings*.json` for the worker.

| Setting | Environment variable | JSON key |
| --- | --- | --- |
| Host | `RABBITMQ__HOSTNAME` | `RabbitMq:HostName` |
| Username | `RABBITMQ__USERNAME` | `RabbitMq:UserName` |
| Password | `RABBITMQ__PASSWORD` | `RabbitMq:Password` |
| Port | `RABBITMQ__PORT` | `RabbitMq:Port` |

If no configuration is provided, the defaults above are used.

## Build & Run

1. Restore and build the solution:
   ```bash
   dotnet build
   ```
2. Start your RabbitMQ broker and confirm the management UI is reachable (default: http://localhost:15672).
3. Open two terminals per scenario—one for the receiver, one for the sender.

### Direct exchange workflow
```bash
dotnet run --project Direct/RabbitMQ.Direct.Receiver
dotnet run --project Direct/RabbitMQ.Direct.Sender
```
The sender prompts for a routing key (`info`, `warning`, `error`) and message text. Matching messages arrive on the receiver queue.

### Fanout exchange workflow
```bash
dotnet run --project Fanout/RabbitMQ.Fanout.Receiver
dotnet run --project Fanout/RabbitMQ.Fanout.Sender
```
Fanout messages are broadcast to every bound queue. Launch multiple receivers to observe parallel delivery.

### Topic exchange workflow
```bash
dotnet run --project Topic/RabbitMQ.Topic.Receiver
dotnet run --project Topic/RabbitMQ.Topic.Sender
```
Try routing keys such as `logs.info`, `logs.error`, or `system.disk.warning` to exercise wildcard bindings.

### Worker service (Topic)
```bash
dotnet run --project Topic.Project/Topic.Sample.Project
```
The worker seeds sample log entries, publishes three topic messages, and listens on `enterprise.topic.exchange` with Polly-backed persistence into the in-memory database.

## Worker Service Architecture
- `RabbitMqListener` registers as a hosted background service. It binds `enterprise.logs.queue` to the enterprise topic exchange, acknowledges messages manually, retries persistence up to three times, and disposes both channel and connection gracefully.
- `MessagePublisher` is a singleton that lazily initialises the RabbitMQ channel through the shared configuration, guaranteeing exchange declaration before publishing.
- `AppDbContext` uses EF Core InMemory for quick testing; swap to a production provider by adjusting `Program.cs`.
- `SeedData` runs asynchronously on startup, populating baseline log entries only when the store is empty.

## Reliability & Operations Notes
- All exchanges and queues are durable. Message publishing sets `DeliveryMode = Persistent`.
- Consumer applications use manual acknowledgements to avoid accidental message loss.
- `PollyPolicies` applies exponential backoff when persisting worker messages, logging each retry attempt.
- Use `RabbitMqConfiguration.CreateFactory()` to build consistent connection factories across projects.

## Next Steps
- Replace EF Core InMemory with SQL Server, PostgreSQL, or another durable store.
- Extend the worker with structured logging and tracing for distributed systems.
- Add integration tests that spin up RabbitMQ via Docker and validate end-to-end flows.


