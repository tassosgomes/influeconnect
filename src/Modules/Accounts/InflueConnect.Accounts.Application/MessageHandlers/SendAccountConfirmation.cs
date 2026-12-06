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
    TimeProvider timeProvider) : IIntegrationEventHandler<AccountCreated>, IIntegrationEventHandler<EmailConfirmationRequested>
{
    public Task HandleAsync(AccountCreated message, CancellationToken cancellationToken)
        => message.Method == "password"
            ? SendAsync(message.EventId, message.AccountId, cancellationToken)
            : Task.CompletedTask;

    public Task HandleAsync(EmailConfirmationRequested message, CancellationToken cancellationToken)
        => SendAsync(message.EventId, message.AccountId, cancellationToken);

    private async Task SendAsync(Guid eventId, Guid accountId, CancellationToken cancellationToken)
    {
        var email = await IssueEmailAsync(eventId, accountId, cancellationToken);
        if (email is null)
        {
            return;
        }

        await emailSender.SendAsync(email, cancellationToken);
        deliveries.Record(eventId);
        await unitOfWork.CommitAsync(CancellationToken.None);
    }

    private async Task<AccountEmail?> IssueEmailAsync(Guid eventId, Guid accountId, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.LockAccountAsync(accountId, cancellationToken);
        var account = await accounts.GetAsync(accountId, cancellationToken);
        if (account.EmailConfirmed || await deliveries.ExistsAsync(eventId, cancellationToken))
        {
            return null;
        }

        var rawToken = OpaqueTokenSecret.Create();
        var now = timeProvider.GetUtcNow();
        var token = OneTimeToken.IssueEmailConfirmation(account.Id, OpaqueTokenSecret.Hash(rawToken), now);
        await tokens.ReplaceAsync(token, now, cancellationToken);

        // Commit the token before the email can be opened by its recipient.
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);

        var url = links.ToWebUri($"/confirmar-email?token={rawToken}");
        return new AccountEmail(
            eventId, account.Email, "Confirme seu e-mail na InflueConnect",
            $"Abra o link para confirmar seu e-mail em até 48 horas:\n{url}", token.Id);
    }
}
