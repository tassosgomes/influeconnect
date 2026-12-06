namespace InflueConnect.Accounts.Application.Interfaces;

public interface IMfaAttempts
{
    TimeSpan? GetBlock(Guid accountId);
    void RecordFailure(Guid accountId);
    void Clear(Guid accountId);
}
