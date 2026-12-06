using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.EndToEndTests.Accounts;

internal sealed class RegistrationMailbox : IAccountEmailSender
{
    public List<AccountEmail> Messages { get; } = [];

    public Task SendAsync(AccountEmail email, CancellationToken cancellationToken)
    {
        Messages.Add(email);
        return Task.CompletedTask;
    }
}
