namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAccessTokenIssuer
{
    string Issue(Guid accountId, string role, DateTimeOffset expiresAt, Guid? sessionVersion);
}
