namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAccountEmailSender
{
    Task SendAsync(AccountEmail email, CancellationToken cancellationToken);
}
