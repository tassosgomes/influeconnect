using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.MessageHandlers;

public sealed class SendAccountConfirmation(
    IAccountRepository accounts,
    IAccountTransactions transactions,
    IEmailConfirmationTokens tokens,
    IEmailDeliveries deliveries,
    IAccountEmailSender emailSender,
    IAccountsUnitOfWork unitOfWork,
    AccountWebLinks links,
    TimeProvider timeProvider) : IIntegrationEventHandler<AccountCreated>
{
    public async Task HandleAsync(AccountCreated message, CancellationToken cancellationToken)
    {
        if (message.Method != "password")
        {
            return;
        }

        var email = await IssueEmailAsync(message, cancellationToken);
        if (email is null)
        {
            return;
        }

        await emailSender.SendAsync(email, cancellationToken);
        deliveries.Record(message.EventId);
        await unitOfWork.CommitAsync(CancellationToken.None);
    }

    private async Task<AccountEmail?> IssueEmailAsync(AccountCreated message, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.LockAccountAsync(message.AccountId, cancellationToken);
        var account = await accounts.GetAsync(message.AccountId, cancellationToken);
        if (account.EmailConfirmed || await deliveries.ExistsAsync(message.EventId, cancellationToken))
        {
            return null;
        }

        var rawToken = EmailConfirmationSecret.Create();
        var now = timeProvider.GetUtcNow();
        var token = OneTimeToken.IssueEmailConfirmation(account.Id, EmailConfirmationSecret.Hash(rawToken), now);
        await tokens.ReplaceAsync(token, now, cancellationToken);

        // Commit the token before the email can be opened by its recipient.
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);

        var url = links.ToWebUri($"/confirmar-email?token={rawToken}");
        return new AccountEmail(
            message.EventId, account.Email, "Confirme seu e-mail na InflueConnect",
            $"Abra o link para confirmar seu e-mail em até 48 horas:\n{url}", token.Id);
    }
}
