namespace InflueConnect.Accounts.Application.Interfaces;

public interface ILoginAttempts
{
    TimeSpan? GetBlock(string normalizedEmail, string origin);
    TimeSpan? Complete(string normalizedEmail, string origin, bool validCredentials);

    /// <summary>Forgets the failures and blocks of the email for every origin.</summary>
    void Clear(string normalizedEmail);
}
