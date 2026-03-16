namespace CalandarSync.Secrets;

public interface ISecretsManager
{
    Task<string?> GetSecretValueAsync(string secret);
}
