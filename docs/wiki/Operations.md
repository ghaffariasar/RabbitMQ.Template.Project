# Operations & Troubleshooting

Guidance for operating the sample solution in local or demo environments.

## Monitoring checklist
- **Broker availability**: confirm the RabbitMQ dashboard (default `http://localhost:15672`) shows all exchanges and queues as `durable`.
- **Consumer liveness**: expect console apps to display `📥 Waiting for messages...` and the worker to log `RabbitMQ Listener started...`.
- **Unacked messages**: use the management UI to watch `Ready` vs `Unacked` counts. Persistent spikes indicate consumers are not acknowledging.
- **Retry visibility**: Polly logs `⚠️ Retrying after error:` messages when a transient failure occurs while persisting.

## Common issues

| Symptom | Diagnosis | Fix |
| --- | --- | --- |
| `Connection refused` on startup | Broker not reachable or wrong host/port. | Update environment variables or `appsettings.json` and restart. |
| Messages stuck in queue | Consumer not running or crashed. | Restart the corresponding receiver or worker. |
| Duplicate processing | Consumer auto-ack enabled accidently. | Ensure `autoAck: false` (already set in samples). |
| Authentication failures | Wrong credentials supplied. | Check `RABBITMQ__USERNAME`/`PASSWORD` or RabbitMQ user settings. |

## Configuration overrides
Set environment variables before running a project:
```powershell
$env:RABBITMQ__HOSTNAME = "your-host"
$env:RABBITMQ__USERNAME = "service-user"
$env:RABBITMQ__PASSWORD = "S3cret!"
dotnet run --project Topic.Project/Topic.Sample.Project
```
Unset the variables afterwards if they should not persist in your shell.

## Useful RabbitMQ CLI commands
- List exchanges: `rabbitmqctl list_exchanges name type durable`.
- List queues: `rabbitmqctl list_queues name durable messages_ready messages_unacknowledged`.
- Purge queue (dev only): `rabbitmqctl purge_queue enterprise.logs.queue`.

## Next steps for production-hardening
- Add structured logging (Serilog, Seq, Elasticsearch) for traceability.
- Externalise configuration via Kubernetes secrets or Azure Key Vault.
- Enable TLS on RabbitMQ and update `ConnectionFactory` with certificates.
- Instrument SLA alerts on queue depth and consumer lag.

