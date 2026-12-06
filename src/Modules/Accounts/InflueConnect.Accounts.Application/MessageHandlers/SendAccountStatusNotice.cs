using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.MessageHandlers;

public sealed class SendAccountStatusNotice(
    IAccountRepository accounts,
    IEmailDeliveries deliveries,
    IAccountEmailSender emailSender,
    IAccountsUnitOfWork unitOfWork)
    : IIntegrationEventHandler<AccountSuspended>, IIntegrationEventHandler<AccountReactivated>
{
    public Task HandleAsync(AccountSuspended message, CancellationToken cancellationToken)
        => SendAsync(message.AccountId, message.EventId, "Sua conta foi suspensa",
            "Sua conta na InflueConnect foi suspensa. Para falar com a equipe, escreva para contato@influeconnect.com.br.",
            cancellationToken);

    public Task HandleAsync(AccountReactivated message, CancellationToken cancellationToken)
        => SendAsync(message.AccountId, message.EventId, "Sua conta foi reativada",
            "Sua conta na InflueConnect foi reativada. Entre novamente para usar a plataforma.", cancellationToken);

    private async Task SendAsync(Guid accountId, Guid eventId, string subject, string text, CancellationToken cancellationToken)
    {
        if (await deliveries.ExistsAsync(eventId, cancellationToken))
        {
            return;
        }

        var account = await accounts.GetAsync(accountId, cancellationToken);
        await emailSender.SendAsync(new AccountEmail(eventId, account.Email, subject, text), cancellationToken);
        deliveries.Record(eventId);
        await unitOfWork.CommitAsync(CancellationToken.None);
    }
}
