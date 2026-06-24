using Bitwarden.Sdk;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CalandarSync.Secrets;

public class BitwardenSettings
{
    public string? AccessToken { get; set; }
    public string? ApiUrl { get; set; }
    public string? IdentityUrl { get; set; }
}

public class BitwardenSecretsManager : ISecretsManager
{
    private readonly BitwardenClient _bitwardenClient;
    private readonly BitwardenSettings _settings;
    private readonly ILogger<BitwardenSecretsManager> _logger;

    public BitwardenSecretsManager(IOptions<BitwardenSettings> settings, ILogger<BitwardenSecretsManager> logger)
    {
        _settings = settings.Value;
        _logger = logger;

        _bitwardenClient = new BitwardenClient(new Bitwarden.Sdk.BitwardenSettings
        {
            ApiUrl = _settings.ApiUrl,
            IdentityUrl = _settings.IdentityUrl
        });

        if (!string.IsNullOrEmpty(_settings.AccessToken))
        {
            _bitwardenClient.Auth.LoginAccessToken(_settings.AccessToken);
        }
    }

    public Task<string?> GetSecretValueAsync(string secret)
    {
        if (string.IsNullOrEmpty(_settings.AccessToken) || string.IsNullOrEmpty(_settings.ApiUrl) || string.IsNullOrEmpty(_settings.IdentityUrl))
        {
            _logger.LogError("Bitwarden credentials are not configured properly in settings.");
            return Task.FromResult<string?>(null);
        }

        try
        {
            var secretResponse = _bitwardenClient.Secrets.Get(new Guid(secret));
            return Task.FromResult(secretResponse?.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch or decrypt secret from Bitwarden.");
            return Task.FromResult<string?>(null);
        }
    }
}
