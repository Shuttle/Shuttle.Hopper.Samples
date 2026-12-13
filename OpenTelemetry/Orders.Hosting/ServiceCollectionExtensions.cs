using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shuttle.Contract;
using Shuttle.Hopper.OpenTelemetry;

namespace Orders.Hosting;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the OpenTelemetry SDK, subscribes to the `Shuttle.Hopper` and `Orders` activity sources and meters,
        ///     and exports traces and metrics over OTLP (to the LGTM stack's collector).  Logs are exported by Serilog; see
        ///     `LoggerConfigurationExtensions.WriteToOpenTelemetry`.
        /// </summary>
        public OpenTelemetryBuilder AddOrdersTelemetry(TelemetryOptions telemetryOptions)
        {
            Guard.AgainstNull(services);
            Guard.AgainstNull(telemetryOptions);
            Guard.AgainstEmpty(telemetryOptions.ServiceName);

            var otlpEndpoint = new Uri(telemetryOptions.OtlpEndpoint);

            services.AddSingleton<IWorkSimulator, WorkSimulator>();

            return services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(telemetryOptions.ServiceName))
                .WithTracing(builder =>
                {
                    builder
                        .SetSampler(new ParentBasedSampler(new IgnoreRootSpanSampler(telemetryOptions.IgnoredRootSpanNames)))
                        .AddSource(HopperTelemetry.ActivitySourceName, OrdersTelemetry.ActivitySourceName)
                        .AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
                })
                .WithMetrics(builder =>
                {
                    builder
                        .AddMeter(HopperTelemetry.MeterName, OrdersTelemetry.MeterName)
                        .AddRuntimeInstrumentation()
                        .AddOtlpExporter((exporterOptions, readerOptions) =>
                        {
                            exporterOptions.Endpoint = otlpEndpoint;
                            readerOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = telemetryOptions.MetricExportIntervalMilliseconds;
                        });
                });
        }
    }
}
