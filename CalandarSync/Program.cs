using CalandarSync.Configuration;
using CalandarSync.Secrets;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// SECRETS
builder.Services.Configure<BitwardenSettings>(options =>
{
    options.ApiUrl = "https://vault.bitwarden.com/api";
    options.IdentityUrl = "https://vault.bitwarden.com/identity";
    options.AccessToken = Environment.GetEnvironmentVariable("BWS_ACCESS_TOKEN");
});
builder.Services.AddSingleton<ISecretsManager, BitwardenSecretsManager>();

// LOGGING
using var serviceProvider = builder.Services.BuildServiceProvider();
var secretsManager = serviceProvider.GetRequiredService<ISecretsManager>();
var loggerSecret = await secretsManager.GetSecretValueAsync(Secret.NewRelicLicenseKey);

builder.Services.AddLoggingConfiguration(builder.Configuration, loggerSecret);

builder.Build().Run();
