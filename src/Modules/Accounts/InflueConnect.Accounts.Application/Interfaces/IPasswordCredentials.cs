namespace InflueConnect.Accounts.Application.Interfaces;

public interface IPasswordCredentials
{
    string HashPassword(string password);
    /// <returns><see langword="false"/> when the credential store refuses the data; nothing is saved.</returns>
    Task<bool> TryCreateAsync(Guid accountId, string email, string passwordHash, CancellationToken cancellationToken);
}
