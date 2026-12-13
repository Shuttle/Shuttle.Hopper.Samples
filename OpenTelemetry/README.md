# OpenTelemetry sample

This sample demonstrates [Shuttle.Hopper.OpenTelemetry](https://www.nuget.org/packages/Shuttle.Hopper.OpenTelemetry): one order is processed by three separate components (each its own process), and the whole flow, from the browser's HTTP request to the completion message, shows up in Grafana as **one distributed trace**, with **correlated logs** and **metrics**.

The telemetry is exported over OTLP to the [Grafana LGTM stack](https://github.com/grafana/docker-otel-lgtm) (**L**oki for logs, **G**rafana for the UI, **T**empo for traces, **M**imir/Prometheus for metrics), which runs locally in a single Docker container.

## How it works

```mermaid
sequenceDiagram
    participant Vue as Orders.Vue
    participant Api as Orders.WebApi
    participant Validation as Orders.Validation.Server
    participant Payment as Orders.Payment.Server
    participant Shipping as Orders.Shipping.Server

    Vue->>Api: POST /v1/orders
    Api-->>Vue: 202 Accepted (order id + trace id)
    Api->>Validation: ValidateOrder (orders-validation-work)
    Validation->>Payment: ProcessPayment (orders-payment-work)
    Payment->>Shipping: ShipOrder (orders-shipping-work)
    Shipping->>Api: CompleteOrder (orders-webapi-work)
    loop every second until completed
        Vue->>Api: GET /v1/orders/{id}
    end
```

1. The Vue application posts an order to the web-api.
2. The web-api records the order in memory with the id of the current trace, and sends a `ValidateOrder` command over Hopper (Azure Storage Queues on Azurite).
3. Each server handles its command, simulates some work (a random 250–1250 ms delay in a span of its own), and sends the next command.
4. The shipping server sends `CompleteOrder` back to the web-api's own inbox, which marks the order as completed.
5. The Vue application polls the web-api and shows the order as completed, with a **View trace** link that opens the trace in Grafana.

Hopper's `TraceContextMiddleware` writes the W3C `traceparent` (and any baggage) into the headers of each outgoing transport message, and the `MessageActivityMiddleware` on the receiving side starts the handler's span as a child of that context. That is how the trace continues across the queues and the processes without any changes to the message handlers.

## Projects

| Project | Description |
| --- | --- |
| `Orders.Messages` | The Hopper commands: `ValidateOrder`, `ProcessPayment`, `ShipOrder` and `CompleteOrder`. |
| `Orders.WebApi.Contracts` | The HTTP payloads: `RegisterOrder` and `Order`. |
| `Orders.Hosting` | Shared hosting concerns: the OpenTelemetry SDK registration (`AddOrdersTelemetry`), the Serilog OTLP sink (`WriteToOpenTelemetry`), the Azure Storage Queues transport (`UseOrdersTransport`), the sample's own `ActivitySource`/`Meter` (`OrdersTelemetry`) and the `IWorkSimulator`. |
| `Orders.WebApi` | Minimal API on http://localhost:5180: `POST /v1/orders` and `GET /v1/orders/{id}` (Scalar UI at `/scalar/v1`), plus an inbox that handles `CompleteOrder`. |
| `Orders.Validation.Server` | Handles `ValidateOrder` and sends `ProcessPayment`. |
| `Orders.Payment.Server` | Handles `ProcessPayment` and sends `ShipOrder`. |
| `Orders.Shipping.Server` | Handles `ShipOrder` and sends `CompleteOrder` to the web-api. |
| `Orders.Vue` | Vue 3 front-end on http://localhost:3020, styled with Tailwind CSS 4 and using Vuetify 4 components. |

Each process reports under its own `service.name`: `orders-webapi`, `orders-validation-server`, `orders-payment-server` and `orders-shipping-server`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 22 or later
- [Docker](https://www.docker.com/) (Docker Desktop on Windows/macOS)

The sample uses `Shuttle.Hopper.OpenTelemetry` 23.2.0, the first version in which the span that creates a message is the parent of the span that handles it.

## 1. Start the LGTM stack and Azurite

From this folder (`OpenTelemetry`):

```bash
docker compose up -d
```

This starts the LGTM stack (see `docker-compose.yml`):

| Container | Image | Host port | Purpose |
| --- | --- | --- | --- |
| `hopper-otel-lgtm` | `grafana/otel-lgtm` | `3300` | Grafana UI: http://localhost:3300 |
| | | `4317` | OTLP gRPC receiver (used by the sample) |
| | | `4318` | OTLP HTTP receiver |

The container includes its own Loki, Tempo, Prometheus and OpenTelemetry Collector, and publishes only the ports above. It can therefore run next to an existing Grafana / Loki / Mimir setup, provided nothing else is listening on `3300`, `4317` or `4318`.

The sample also needs Azurite on port `10001` (`UseDevelopmentStorage=true`). If Azurite isn't already running, start it with the opt-in `azurite` profile:

```bash
docker compose --profile azurite up -d
```

The LGTM container takes about a minute to start all of its components (Grafana is the last). It is ready once its log lists the endpoints and http://localhost:3300 responds:

```bash
docker logs -f hopper-otel-lgtm
```

Open Grafana at http://localhost:3300. Anonymous access is enabled; should a sign-in be requested, the default credentials are `admin` / `admin`.

The Grafana port is mapped to `3300` rather than `3000` to avoid clashing with local dev servers. If you change it, also change `VITE_GRAFANA_URL` in `Orders.Vue/.env`.

## 2. Run the web-api and the servers

Each .NET project's `Properties/launchSettings.json` sets `CONFIGURATION_FOLDER` to `.`, which is where `appsettings.json` is read from.

Four processes have to run at the same time: `Orders.WebApi`, `Orders.Validation.Server`, `Orders.Payment.Server` and `Orders.Shipping.Server`. Because `dotnet run` only returns once the application stops, running the four `dotnet run` commands one after the other in a single terminal starts only the first one. Use one of the options below.

### Option 1: `run.ps1` (recommended)

The `run.ps1` script in this folder builds the solution once and then starts each project with `dotnet run --no-build`, so that the four projects don't build the shared projects at the same time (and fail on locked files). It runs in PowerShell 7 (`pwsh`) and in Windows PowerShell 5.1:

```powershell
./run.ps1                          # each project in its own console window (default)
./run.ps1 -Mode Tabs               # each project in its own tab of a new Windows Terminal window
./run.ps1 -Mode Console            # all projects in the current console; Ctrl+C stops them all
./run.ps1 -IncludeVue              # also start the Vue application (step 3), running `npm install` if needed
./run.ps1 -NoBuild                 # skip the build
```

| Mode | Description |
| --- | --- |
| `Windows` | The default. Each project runs in a console window of its own, titled after the project. Close a window (or press Ctrl+C in it) to stop that project. Windows only. |
| `Tabs` | Each project runs in a tab of a new [Windows Terminal](https://aka.ms/terminal) window. Requires `wt` on the `PATH`. |
| `Console` | All projects run in the current console and their output is interleaved; Ctrl+C stops them all. This is also the mode that is used on Linux and macOS. |

If script execution is blocked, run it with `pwsh -ExecutionPolicy Bypass -File ./run.ps1`.

### Option 2: Visual Studio

`OpenTelemetry.slnLaunch` contains a shared multi-project launch profile, **Orders (web-api + servers)**, which starts all four projects (Visual Studio 2022 17.11 or later). Open `OpenTelemetry.slnx`, select the profile in the startup project drop-down on the toolbar and press F5 (or Ctrl+F5 to run without debugging).

To set it up by hand instead: right-click the solution, select **Configure Startup Projects…**, select **Multiple startup projects** and set the **Action** of the four projects to **Start**.

### Option 3: Rider

`.run/Orders.run.xml` contains a compound run configuration, **Orders (web-api + servers)**, that starts the launch profiles of all four projects. Open `OpenTelemetry.slnx`, select the configuration in the run configurations drop-down and run (or debug) it.

To set it up by hand instead: select **Edit Configurations…**, add a **Compound** configuration and add the launch settings configuration of each of the four projects to it.

### Option 4: Manually from the command line

Build once, then run each project in its own terminal, from this folder:

```bash
dotnet build OpenTelemetry.slnx
dotnet run --no-build --project Orders.WebApi/Orders.WebApi.csproj
dotnet run --no-build --project Orders.Validation.Server/Orders.Validation.Server.csproj
dotnet run --no-build --project Orders.Payment.Server/Orders.Payment.Server.csproj
dotnet run --no-build --project Orders.Shipping.Server/Orders.Shipping.Server.csproj
```

The same can be done with a single PowerShell command that opens a window per project, which is what `./run.ps1` does:

```powershell
dotnet build OpenTelemetry.slnx; "Orders.WebApi","Orders.Validation.Server","Orders.Payment.Server","Orders.Shipping.Server" | ForEach-Object { Start-Process pwsh -ArgumentList "-NoExit","-Command","dotnet run --no-build --project $_/$_.csproj" }
```

On Linux or macOS, the projects can be started as background jobs of the current shell (their output is interleaved):

```bash
dotnet build OpenTelemetry.slnx
trap 'kill $(jobs -p) 2>/dev/null' INT TERM
for project in Orders.WebApi Orders.Validation.Server Orders.Payment.Server Orders.Shipping.Server; do
  dotnet run --no-build --project "$project/$project.csproj" &
done
wait                                  # Ctrl+C stops them all
```

### Once the projects are running

Hopper creates the queues (`orders-webapi-work`, `orders-validation-work`, `orders-payment-work`, `orders-shipping-work` and `orders-error`) on startup.

The console output ends each log line with the trace id, so you can already see the same id appear in all four processes.

## 3. Run the Vue application

```bash
cd Orders.Vue
npm install
npm run dev
```

Open http://localhost:3020, enter a customer name and an amount, and select **Submit order**. The order is listed as **Processing** and, after a few seconds, as **Completed** with its tracking number and the end-to-end duration. Submit a few orders so that the metrics have something to show.

The web-api URL and the Grafana URL are set in `Orders.Vue/.env` (`VITE_ORDERS_API_URL` and `VITE_GRAFANA_URL`).

## 4. View the results in Grafana

Traces show up within a few seconds. Metrics are exported every 10 seconds (`Orders:Telemetry:MetricExportIntervalMilliseconds`).

### Traces (Tempo)

The quickest way is the **View trace** link next to an order in the Vue application, which opens the trace in Grafana's **Explore** view.

To find traces yourself:

1. In Grafana open **Explore** (compass icon in the left menu) and select the **Tempo** data source.
2. Either paste a trace id (shown under each order in the Vue application and at the end of each console log line) into the **TraceQL** query, or select the **Search** query type and filter on **Service Name** `orders-webapi`.
3. Select **Run query**, then a trace in the results.

You can also find traces with TraceQL queries such as:

```
{ resource.service.name = "orders-webapi" && span.http.request.method = "POST" }
{ span.orders.order_id = "<order id>" }
{ name = "Orders.Messages.v1.ShipOrder" }
```

The trace contains spans from all four services:

```
orders-webapi             POST /v{version:apiVersion}/orders                (ASP.NET Core request)
orders-webapi               TransportMessageMiddleware            [producer] (Hopper: create ValidateOrder)
orders-webapi                 DispatchTransportMessageMiddleware  [producer] (Hopper: dispatch to the queue)
orders-validation-server      Orders.Messages.v1.ValidateOrder    [consumer] (Hopper: handle message)
orders-validation-server        validate-order                               (Orders: simulated work)
orders-validation-server        TransportMessageMiddleware        [producer] (Hopper: create ProcessPayment)
orders-validation-server          DispatchTransportMessageMiddleware
orders-payment-server             Orders.Messages.v1.ProcessPayment
orders-payment-server               process-payment
orders-payment-server               TransportMessageMiddleware
orders-payment-server                 DispatchTransportMessageMiddleware
orders-shipping-server                Orders.Messages.v1.ShipOrder
orders-shipping-server                  ship-order
orders-shipping-server                  TransportMessageMiddleware
orders-shipping-server                    DispatchTransportMessageMiddleware
orders-webapi                           Orders.Messages.v1.CompleteOrder
```

Each `TransportMessageMiddleware` span covers creating (assembling and serializing) a message. Its trace context is the one written to the message headers, so it is the parent of both the span that dispatches the message to the queue and the span that handles the message in the next service.

Things to look at:

- The gap between a dispatch span and the next handle span is the time the message spent in the queue (including inbox polling).
- The create, dispatch and handle spans carry the `hopper.message.id` and `hopper.message.type` attributes (and `hopper.message.correlation_id` where set); the dispatch spans also carry `hopper.message.recipient`, the queue that the message was sent to.
- The `validate-order`, `process-payment` and `ship-order` spans carry `orders.order_id`. The web-api only adds that value as **baggage** on the request's activity; Hopper carries the baggage in the message headers along with the trace context, and each server reads it from there.

### Logs (Loki)

1. In **Explore** select the **Loki** data source.
2. Switch the query editor to **Code** and enter, for example:

   ```
   {service_name=~"orders-.*"}
   ```

   To see only the log lines of a single trace, across all four services:

   ```
   {service_name=~"orders-.*"} | trace_id="<trace id>"
   ```

3. Expand a log line to see its attributes, such as `OrderId` and `CustomerName` (from the Serilog message template), and its `trace_id` / `span_id`.

The logs are written by Serilog. Because Serilog records the current `Activity`'s trace and span ids on each log event, and the Serilog OpenTelemetry sink exports them, every log line written inside a message handler is linked to the trace. In the Tempo trace view, the log icon next to a span (**Logs for this span**) jumps to the matching log lines.

### Metrics (Prometheus / Mimir)

1. In **Explore** select the **Prometheus** data source.
2. Use the **Metrics browser** (or start typing `hopper_` or `orders_`) to see the available metrics.

OpenTelemetry metric names are translated to Prometheus names: dots become underscores, counters get a `_total` suffix, and the unit is appended (`ms` becomes `_milliseconds`). The `service.name` of each process becomes the `job` label. Some useful queries:

```promql
# messages sent per second, per service
sum by (job) (rate(hopper_messages_sent_total[1m]))

# messages received per second, per queue
sum by (hopper_transport_name) (rate(hopper_messages_received_total[1m]))

# handler exceptions (should stay empty)
sum by (job, hopper_message_type) (increase(hopper_handler_exceptions_total[5m]))

# 95th percentile of the end-to-end order processing duration (recorded by the web-api)
histogram_quantile(0.95, sum by (le) (rate(orders_processing_duration_milliseconds_bucket[5m])))

# average simulated work duration per component
sum by (orders_operation) (rate(orders_work_duration_milliseconds_sum[5m]))
  / sum by (orders_operation) (rate(orders_work_duration_milliseconds_count[5m]))

# orders registered vs completed
sum(orders_registered_total)
sum(orders_completed_total)
```

The full list of Hopper metrics is in the [Shuttle.Hopper.OpenTelemetry README](https://github.com/Shuttle/Shuttle.Hopper/tree/master/Shuttle.Hopper.OpenTelemetry). Each process also exports .NET runtime metrics (`dotnet_*`, for example `dotnet_gc_collections_total`), and the web-api exports ASP.NET Core metrics (`http_server_request_duration_seconds_*`).

These names were checked against `grafana/otel-lgtm` v0.43.0 (Prometheus 3.16). If a name doesn't match in another version, look it up in the metrics browser.

### Drilldown apps

Recent Grafana versions also have **Drilldown** apps (left menu: **Drilldown → Traces / Logs / Metrics**), which let you browse the same data without writing queries; filter on `service.name` / `service_name` starting with `orders-`.

## How the instrumentation is wired

Hopper is instrumented with a single call on the `HopperBuilder` (in each `Program.cs`):

```csharp
services
    .AddHopper(options => configuration.GetSection(HopperOptions.SectionName).Bind(options))
    .AddOpenTelemetry()
    .AddMessageHandlersFrom(typeof(Program).Assembly)
    .UseOrdersTransport(configuration);
```

The package only uses `System.Diagnostics` (`ActivitySource` / `Meter`), so the OpenTelemetry SDK still has to subscribe to the `Shuttle.Hopper` names and export the data. That is done in `Orders.Hosting/ServiceCollectionExtensions.cs`:

```csharp
services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(telemetryOptions.ServiceName))
    .WithTracing(builder => builder
        .SetSampler(new ParentBasedSampler(new IgnoreRootSpanSampler(telemetryOptions.IgnoredRootSpanNames)))
        .AddSource(HopperTelemetry.ActivitySourceName, OrdersTelemetry.ActivitySourceName)
        .AddOtlpExporter(...))
    .WithMetrics(builder => builder
        .AddMeter(HopperTelemetry.MeterName, OrdersTelemetry.MeterName)
        .AddRuntimeInstrumentation()
        .AddOtlpExporter(...));
```

The web-api adds ASP.NET Core instrumentation on top of that. Its tracing filter only records `POST` requests, so the front-end's status polling doesn't create a trace every second.

Logs are exported by Serilog's OpenTelemetry sink (`Orders.Hosting/LoggerConfigurationExtensions.cs`), with the same `service.name` resource attribute.

### The `IgnoreRootSpanSampler`

Hopper wraps **every** invocation of a composite middleware in a span, and that includes each poll of an inbox, even when the queue is empty. Those `InboxMessageMiddleware` spans have no parent, so each one would show up in Tempo as a separate single-span trace, several times a second per process. The span for a message that is actually handled is parented to the trace context from the message headers, so it does not depend on the inbox span.

The sample therefore uses a `ParentBasedSampler` whose root sampler (`IgnoreRootSpanSampler`) drops root spans with a name listed in `Orders:Telemetry:IgnoredRootSpanNames`. Remove `InboxMessageMiddleware` from that list in `appsettings.json` to see the polling spans.

## Configuration

Each project's `appsettings.json` has an `Orders:Telemetry` section:

```json
"Orders": {
  "Telemetry": {
    "ServiceName": "orders-webapi",
    "OtlpEndpoint": "http://localhost:4317",
    "MetricExportIntervalMilliseconds": 10000,
    "IgnoredRootSpanNames": [
      "InboxMessageMiddleware"
    ]
  }
}
```

| Setting | Description |
| --- | --- |
| `ServiceName` | The OpenTelemetry `service.name` resource attribute (`job` label in Prometheus, `service_name` label in Loki). |
| `OtlpEndpoint` | The OTLP gRPC endpoint of the collector in the LGTM container. |
| `MetricExportIntervalMilliseconds` | How often metrics are exported; the OpenTelemetry default is 60 seconds. |
| `IgnoredRootSpanNames` | Root spans that are dropped by the `IgnoreRootSpanSampler`. |

The queues and message routes are configured under `Shuttle:Hopper`, and the Azure Storage connection string under `ConnectionStrings:azure`.

## Clean up

```bash
docker compose --profile azurite down        # stop the containers, keep the telemetry data
docker compose --profile azurite down -v     # stop the containers and remove the telemetry data
```

## Troubleshooting

- **Nothing in Grafana:** check that the LGTM container is running (`docker ps`), that it has finished starting (`docker logs hopper-otel-lgtm`), and that nothing else is listening on port `4317`.
- **Orders stay in Processing:** check that all three servers are running and that Azurite is reachable on port `10001`. A message that fails repeatedly ends up in the `orders-error` queue.
- **`Environment variable CONFIGURATION_FOLDER has not been set`:** run the projects using their launch profile (the default for `dotnet run`), or set `CONFIGURATION_FOLDER` to the folder that contains `appsettings.json`.
- **The web-api was restarted:** orders are only kept in memory, so completions for orders from before the restart are logged as warnings and ignored.
