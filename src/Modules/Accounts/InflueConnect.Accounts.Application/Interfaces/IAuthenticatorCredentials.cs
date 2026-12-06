namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAuthenticatorCredentials
{
    Task<string?> ResetKeyAsync(Guid accountId, CancellationToken cancellationToken);
    Task<string?> GetKeyAsync(Guid accountId, CancellationToken cancellationToken);
    Task<bool> VerifyCodeAsync(Guid accountId, string code, CancellationToken cancellationToken);
    Task<bool> TryEnableAsync(Guid accountId, CancellationToken cancellationToken);
}
