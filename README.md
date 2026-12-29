# Shuttle.Hopper.Samples

Samples that illustrate how to get started with Shuttle.Hopper.  Each sample is a separate solution in its own folder:

| Folder | Solution | Description |
| --- | --- | --- |
| [`Messaging`](Messaging/README.md) | `Messaging/Messaging.slnx` | A `Client`, `Server` and `Subscriber` that demonstrate various messaging patterns: request/response, publish/subscribe, deferred messages, an additional (priority) inbox and a Kafka stream inbox. |
| [`OpenTelemetry`](OpenTelemetry/README.md) | `OpenTelemetry/OpenTelemetry.slnx` | Demonstrates [Shuttle.Hopper.OpenTelemetry](https://www.nuget.org/packages/Shuttle.Hopper.OpenTelemetry): a Vue front-end and a minimal web-api start an order that is processed by three separate servers, and the distributed trace, logs and metrics are viewed in the Grafana LGTM stack running locally in Docker. |
| [`PlugIns`](PlugIns/README.md) | `PlugIns/PlugIns.slnx` | Demonstrates [Shuttle.Hopper.Plugins](https://www.nuget.org/packages/Shuttle.Hopper.Plugins): an endpoint that uses RabbitMQ without referencing the transport, which is loaded from a plugin folder at runtime. |

See each folder's `README.md` for the infrastructure that it requires and how to run it.
