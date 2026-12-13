using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orders.Hosting;
using Serilog;
using Shuttle.Hopper;
using Shuttle.Hopper.OpenTelemetry;

namespace Orders.Validation.Server;

internal class Program
{
    private static async Task Main()
    {
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

        var configuration = new ConfigurationBuilder()
            .AddJsonFile(HostConfiguration.GetAppSettingsPath())
            .AddEnvironmentVariables()
            .Build();

        var telemetryOptions = configuration.GetTelemetryOptions();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .WriteToOpenTelemetry(telemetryOptions)
            .CreateLogger();

        try
        {
            await Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services
                        .AddSingleton<IConfiguration>(configuration)
                        .AddLogging(builder =>
                        {
                            builder
                                .ClearProviders()
                                .AddSerilog(dispose: true);
                        })
                        .AddOrdersTelemetry(telemetryOptions);

                    services
                        .AddHopper(options =>
                        {
                            configuration.GetSection(HopperOptions.SectionName).Bind(options);
                        })
                        .AddOpenTelemetry()
                        .AddMessageHandlersFrom(typeof(Program).Assembly)
                        .UseOrdersTransport(configuration);
                })
                .Build()
                .RunAsync();
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
