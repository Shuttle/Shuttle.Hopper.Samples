# PlugIns

Demonstrates [Shuttle.Hopper.Plugins](https://www.nuget.org/packages/Shuttle.Hopper.Plugins): an endpoint that sends messages to itself using RabbitMQ, without having any reference to the RabbitMQ transport. The transport is loaded from a folder when the endpoint starts.

| Folder | Description |
| --- | --- |
| `Endpoint` | The console application. It references only `Shuttle.Hopper.Plugins`. |
| `Transports.RabbitMQ` | A project without code that is published to gather `Shuttle.Hopper.RabbitMQ`, and all its dependencies, into a plugin folder. |
| `settings/rabbitmq/settings.json` | Activates and configures the `rabbitmq` plugin. |
| `transports/rabbitmq` | The published plugin; created in step 2 and not under source control. |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) (Docker Desktop on Windows/macOS)

Run all the commands from this folder (`PlugIns`).

## 1. Start RabbitMQ

```bash
docker compose up -d
```

The management UI is available at http://localhost:15672 (`guest` / `guest`).

## 2. Publish the plugin

```bash
dotnet publish Transports.RabbitMQ -c Release -o transports/rabbitmq
```

## 3. Run the endpoint

```bash
dotnet run --project Endpoint
```

Type a message and press `enter`:

```text
[plugin] : name = 'rabbitmq' / scheme = 'rabbitmq' / configurations = 'local'
Type a message and press [enter] to send it; an empty line stops the endpoint.
hello
[sent] : hello
[received] : hello
```

## Things to try

- Remove the `transports/rabbitmq` folder, or rename `settings/rabbitmq/settings.json`, and run the endpoint to see how a missing plugin is reported.
- Override a value in `settings.json` using the endpoint's own configuration, such as an environment variable or, as follows, a command-line argument:

  ```bash
  dotnet run --project Endpoint -- --Shuttle:Hopper:Transports:rabbitmq:Options:local:Password=incorrect
  ```

## Clean up

```bash
docker compose down
```
