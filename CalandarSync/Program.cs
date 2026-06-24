using CalandarSync.Secrets;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var isProduction = !builder.Environment.IsDevelopment();

if (isProduction)
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .WithLogging(logging =>
        {
            logging.AddOtlpExporter((exporterOptions, processorOptions) =>
            {
                // Send Logs instantly (Azure Fix)
                processorOptions.ExportProcessorType = ExportProcessorType.Simple;
            });
        });
}

// SECRETS
builder.Services.Configure<BitwardenSettings>(options =>
{
    options.ApiUrl = "https://vault.bitwarden.com/api";
    options.IdentityUrl = "https://vault.bitwarden.com/identity";
    options.AccessToken = Environment.GetEnvironmentVariable("BWS_ACCESS_TOKEN");
});
builder.Services.AddSingleton<ISecretsManager, BitwardenSecretsManager>();
builder.Services.AddHttpClient();

builder.Build().Run();
