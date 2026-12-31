# PlugIns

Demonstrates [Shuttle.Plugins](https://www.nuget.org/packages/Shuttle.Plugins): an endpoint that sends messages to itself using RabbitMQ, without having any reference to the RabbitMQ transport. The transport is loaded from a folder when the endpoint starts.

| Folder | Description |
| --- | --- |
| `Endpoint` | The console application. It references only `Shuttle.Hopper` and `Shuttle.Plugins`. |
| `get-plugin.ps1` | Downloads a transport package, and all its dependencies, into a plugin folder. |
| `Endpoint/Shuttle.Hopper.RabbitMQ.settings.json` | Activates and configures the `Shuttle.Hopper.RabbitMQ` plugin. |
| `plugins/Shuttle.Hopper.RabbitMQ` | The plugin; created in step 2 and not under source control. |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PowerShell](https://learn.microsoft.com/powershell/)
- [Docker](https://www.docker.com/) (Docker Desktop on Windows/macOS)

Run all the commands from this folder (`PlugIns`).

## 1. Start RabbitMQ

```bash
docker compose up -d
```

The management UI is available at http://localhost:15672 (`guest` / `guest`).

## 2. Download the transport

```powershell
./get-plugin.ps1 -Package Shuttle.Hopper.RabbitMQ -Version 24.0.0-rc.1
```

This is a step that would typically be performed when an application is packaged; nothing is downloaded when the endpoint runs.

## 3. Run the endpoint

```bash
dotnet run --project Endpoint
```

Type a message and press `enter`:

```text
[plugin] : name = 'Shuttle.Hopper.RabbitMQ' / version = '24.0.0.0'
Type a message and press [enter] to send it; an empty line stops the endpoint.
hello
[sent] : hello
[received] : hello
```

## Things to try

- Remove the `plugins/Shuttle.Hopper.RabbitMQ` folder, or rename `Endpoint/Shuttle.Hopper.RabbitMQ.settings.json`, and run the endpoint to see how a missing plugin is reported.
- Override a value in the settings file using the endpoint's own configuration, such as an environment variable or, as follows, a command-line argument:

  ```bash
  dotnet run --project Endpoint -- --Shuttle:Plugins:Shuttle.Hopper.RabbitMQ:Options:local:Password=incorrect
  ```

## Clean up

```bash
docker compose down
```
