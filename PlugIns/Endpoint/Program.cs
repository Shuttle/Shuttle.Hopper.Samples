using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shuttle.Hopper;
using Shuttle.Hopper.Plugins;

namespace Endpoint;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Services
            .AddHopper(options => builder.Configuration.GetSection(HopperOptions.SectionName).Bind(options))
            .AddMessageHandlersFrom(typeof(Program).Assembly)
            .UseTransportPlugins(builder.Configuration, options =>
            {
                options.PluginFolder = builder.Configuration["PluginFolder"]!;
                options.SettingsFolder = builder.Configuration["SettingsFolder"]!;
            });

        using var host = builder.Build();

        foreach (var plugin in host.Services.GetServices<TransportPluginRegistration>())
        {
            Console.WriteLine($"[plugin] : name = '{plugin.Name}' / scheme = '{plugin.Scheme}' / configurations = '{string.Join(", ", plugin.ConfigurationNames)}'");
        }

        await host.StartAsync();

        Console.WriteLine("Type a message and press [enter] to send it; an empty line stops the endpoint.");

        await using (var scope = host.Services.CreateAsyncScope())
        {
            var bus = scope.ServiceProvider.GetRequiredService<IBus>();

            while (Console.ReadLine() is { Length: > 0 } text)
            {
                await bus.SendAsync(new TextMessage { Text = text }, message => message.ToSelf());

                Console.WriteLine($"[sent] : {text}");
            }
        }

        await host.StopAsync();
    }
}
