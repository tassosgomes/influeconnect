namespace InflueConnect.Accounts.Application.Interfaces;

public interface ILoginAttempts
{
    TimeSpan? GetBlock(string normalizedEmail);
    TimeSpan? Complete(string normalizedEmail, bool validCredentials);
    void Clear(string normalizedEmail);
}
