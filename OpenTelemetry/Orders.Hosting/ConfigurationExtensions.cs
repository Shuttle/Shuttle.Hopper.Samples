using Microsoft.Extensions.Configuration;
using Shuttle.Contract;

namespace Orders.Hosting;

public static class ConfigurationExtensions
{
    extension(IConfiguration configuration)
    {
        public TelemetryOptions GetTelemetryOptions()
        {
            var telemetryOptions = new TelemetryOptions();

            Guard.AgainstNull(configuration).GetSection(TelemetryOptions.SectionName).Bind(telemetryOptions);

            return telemetryOptions;
        }
    }
}
