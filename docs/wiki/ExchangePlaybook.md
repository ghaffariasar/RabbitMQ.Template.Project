# Exchange Playbook

This playbook summarises how each RabbitMQ exchange type is exercised in the solution, the routing keys involved, and when to prefer one pattern over another.

## Direct Exchange
- **Projects**: `RabbitMQ.Direct.Sender`, `RabbitMQ.Direct.Receiver`
- **Exchange**: `test.direct.exchange`
- **Routing keys**: `info`, `warning`, `error`
- **Queue**: `queue.logs`

| Scenario | Recommended? | Notes |
| --- | --- | --- |
| Log level filtering | ✅ | Each routing key maps to a severity, and consumers opt in by binding the keys they need. |
| User-specific notifications | ✅ | One queue per user or tenant, bound to a dedicated routing key. |
| Broadcast to everyone | ❌ | Prefer Fanout when routing key is irrelevant. |

### How to test
1. Start the receiver: `dotnet run --project Direct/RabbitMQ.Direct.Receiver`
2. Launch the sender: `dotnet run --project Direct/RabbitMQ.Direct.Sender`
3. Enter a severity and message; the receiver prints `✅ Received [key] → message`.

## Fanout Exchange
- **Projects**: `RabbitMQ.Fanout.Sender`, `RabbitMQ.Fanout.Receiver`
- **Exchange**: `test.fanout.exchange`
- **Routing keys**: ignored
- **Queue**: `test.fanout.queue` (you can spawn multiple endpoints to observe duplication)

| Scenario | Recommended? | Notes |
| --- | --- | --- |
| Cache invalidation | ✅ | Every subscriber receives the signal simultaneously. |
| Metrics streaming | ✅ | Broadcast metrics to all processors for aggregation. |
| Selective routing | ❌ | There is no filtering; use Direct or Topic instead. |

### How to test
1. Start one or more receivers.
2. Run the sender and type messages; all receivers display the same payload.

## Topic Exchange
- **Projects**: `RabbitMQ.Topic.Sender`, `RabbitMQ.Topic.Receiver`, `Topic.Sample.Project`
- **Exchange**: `test.topic.exchange` (console) / `enterprise.topic.exchange` (worker)
- **Routing keys**: wildcard patterns like `logs.info`, `system.#`, `metrics.cpu.warning`
- **Queues**: `test.topic.queue`, `enterprise.logs.queue`

| Scenario | Recommended? | Notes |
| --- | --- | --- |
| Hierarchical domains | ✅ | Compose routing keys like `domain.subdomain.action`. |
| Multi-tenant fanout | ✅ | Use tenant as first segment, wildcard the rest for cross-tenant processing. |
| Single action pipe | ⚠️ | If you never use wildcards, Direct exchange may be simpler. |

### Wildcard refresher
- `*` matches **one** segment (`logs.*` accepts `logs.info` but not `logs.error.high`).
- `#` matches **zero or more** segments (`system.#` covers `system`, `system.disk.warning`, etc.).

### How to test
1. Start `RabbitMQ.Topic.Receiver`.
2. Publish messages from `RabbitMQ.Topic.Sender` using various keys (e.g., `system.disk.warning`).
3. Run the worker project to see enterprise-level routing with persistence and retries.

## Configuration Snapshot
All samples rely on the shared connection helper defined in `Shared/RabbitMqConfiguration.cs`. Override host, credentials, or port via environment variables (`RABBITMQ__HOSTNAME` etc.) to point at remote brokers.

