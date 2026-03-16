using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace CalandarSync.Configuration;

public static class ConfigureLogging
{
    public static void AddLoggingConfiguration(this IServiceCollection services, IConfiguration configuration, string? loggerLicenceKey)
    {
        var loggerConfiguration = new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .WriteTo.Console();

        if (!string.IsNullOrEmpty(loggerLicenceKey))
        {
            loggerConfiguration.WriteTo.NewRelicLogs(
                endpointUrl: "https://log-api.eu.newrelic.com/log/v1",
                applicationName: "Calandar Filter",
                licenseKey: loggerLicenceKey);
        }

        Log.Logger = loggerConfiguration.CreateLogger();

        // Replace default logging with Serilog
        services.AddLogging(lb =>
        {
            lb.ClearProviders();
            lb.AddSerilog();
        });
    }
}
