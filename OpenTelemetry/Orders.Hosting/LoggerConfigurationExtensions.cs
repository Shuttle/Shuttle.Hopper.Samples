using Serilog;
using Serilog.Sinks.OpenTelemetry;
using Shuttle.Contract;

namespace Orders.Hosting;

public static class LoggerConfigurationExtensions
{
    extension(LoggerConfiguration loggerConfiguration)
    {
        /// <summary>
        ///     Exports log events over OTLP (to the LGTM stack's collector, and on to Loki).  Serilog captures the current
        ///     `Activity` trace and span ids on each log event, so every log written within a message handler is
        ///     correlated with the distributed trace.
        /// </summary>
        public LoggerConfiguration WriteToOpenTelemetry(TelemetryOptions telemetryOptions)
        {
            Guard.AgainstNull(loggerConfiguration);
            Guard.AgainstNull(telemetryOptions);

            return loggerConfiguration.WriteTo.OpenTelemetry(options =>
            {
                options.Endpoint = telemetryOptions.OtlpEndpoint;
                options.Protocol = OtlpProtocol.Grpc;
                options.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = telemetryOptions.ServiceName
                };
            });
        }
    }
}
