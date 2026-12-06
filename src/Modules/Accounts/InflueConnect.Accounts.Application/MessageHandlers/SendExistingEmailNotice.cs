using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.MessageHandlers;

public sealed class SendExistingEmailNotice(
    IAccountRepository accounts,
    IEmailDeliveries deliveries,
    IAccountEmailSender emailSender,
    IAccountsUnitOfWork unitOfWork,
    AccountWebLinks links) : IIntegrationEventHandler<ExistingEmailRegistration>
{
    public async Task HandleAsync(ExistingEmailRegistration message, CancellationToken cancellationToken)
    {
        if (await deliveries.ExistsAsync(message.EventId, cancellationToken))
        {
            return;
        }

        var account = await accounts.GetAsync(message.AccountId, cancellationToken);
        var login = links.ToWebUri("/entrar");
        var reset = links.ToWebUri("/esqueci-senha");
        var email = new AccountEmail(
            message.EventId, account.Email, "Tentativa de cadastro na InflueConnect",
            $"Foi solicitado um cadastro para este e-mail. Se foi você, entre em {login} ou redefina a senha em {reset}.");

        await emailSender.SendAsync(email, cancellationToken);
        deliveries.Record(message.EventId);
        await unitOfWork.CommitAsync(CancellationToken.None);
    }
}
