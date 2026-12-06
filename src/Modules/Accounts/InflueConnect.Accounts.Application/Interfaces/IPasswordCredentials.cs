namespace InflueConnect.Accounts.Application.Interfaces;

public interface IPasswordCredentials
{
    Task<bool> VerifyPasswordAsync(Guid? accountId, string password, CancellationToken cancellationToken);
    Task<bool> HasTwoFactorAsync(Guid accountId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetLoginMethodsAsync(Guid accountId, CancellationToken cancellationToken);
    Task<bool> TrySetPasswordAsync(Guid accountId, string password, CancellationToken cancellationToken);
    string HashPassword(string password);
    /// <returns><see langword="false"/> when the credential store refuses the data; nothing is saved.</returns>
    Task<bool> TryCreateAsync(Guid accountId, string email, string passwordHash, CancellationToken cancellationToken);
    Task<bool> TryCreateConfirmedWithoutPasswordAsync(Guid accountId, string email, CancellationToken cancellationToken);
}
