using Asp.Versioning;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Orders.Hosting;
using Orders.WebApi.Endpoints;
using Scalar.AspNetCore;
using Serilog;
using Shuttle.Hopper;
using Shuttle.Hopper.OpenTelemetry;

namespace Orders.WebApi;

public class Program
{
    public static async Task Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);

        var webApplicationBuilder = WebApplication.CreateBuilder(args);
        var configuration = webApplicationBuilder.Configuration;

        configuration
            .AddJsonFile(HostConfiguration.GetAppSettingsPath())
            .AddEnvironmentVariables();

        var telemetryOptions = configuration.GetTelemetryOptions();

        webApplicationBuilder.Host.UseSerilog((context, loggerConfiguration) =>
            loggerConfiguration
                .ReadFrom.Configuration(context.Configuration)
                .WriteToOpenTelemetry(telemetryOptions));

        var apiVersion1 = new ApiVersion(1, 0);

        webApplicationBuilder.Services
            .AddSingleton<IOrderStore, OrderStore>()
            .AddOrdersTelemetry(telemetryOptions)
            .WithTracing(builder =>
            {
                // Only the request that registers an order starts a trace; the front-end's status polling is ignored.
                builder.AddAspNetCoreInstrumentation(options => options.Filter = httpContext => HttpMethods.IsPost(httpContext.Request.Method));
            })
            .WithMetrics(builder =>
            {
                builder.AddAspNetCoreInstrumentation();
            });

        webApplicationBuilder.Services
            .AddHopper(options =>
            {
                configuration.GetSection(HopperOptions.SectionName).Bind(options);
            })
            .AddOpenTelemetry()
            .AddMessageHandlersFrom(typeof(Program).Assembly)
            .UseOrdersTransport(configuration);

        webApplicationBuilder.Services
            .AddApiVersioning(options =>
            {
                options.DefaultApiVersion = apiVersion1;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
                options.ReportApiVersions = true;
            })
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            })
            .AddOpenApi();

        webApplicationBuilder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            });
        });

        var app = webApplicationBuilder.Build();

        app.UseCors();

        app.MapOpenApi().WithDocumentPerVersion();
        app.MapScalarApiReference(options =>
        {
            options
                .WithTitle("Orders API")
                .WithTheme(ScalarTheme.DeepSpace);
        });

        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(apiVersion1)
            .ReportApiVersions()
            .Build();

        await app
            .MapOrderEndpoints(versionSet)
            .RunAsync();
    }
}
