using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Accounts.Application.MessageHandlers;

public sealed class SendPasswordReset(
    IAccountRepository accounts,
    IAccountTransactions transactions,
    IOneTimeTokens tokens,
    IPasswordCredentials credentials,
    IEmailDeliveries deliveries,
    IAccountEmailSender emailSender,
    IAccountsUnitOfWork unitOfWork,
    AccountWebLinks links,
    TimeProvider clock) : IIntegrationEventHandler<PasswordResetRequested>
{
    public async Task HandleAsync(PasswordResetRequested message, CancellationToken cancellationToken)
    {
        var email = await IssueEmailAsync(message, cancellationToken);
        if (email is null)
        {
            return;
        }

        await emailSender.SendAsync(email, cancellationToken);
        deliveries.Record(message.EventId);
        await unitOfWork.CommitAsync(CancellationToken.None);
    }

    private async Task<AccountEmail?> IssueEmailAsync(PasswordResetRequested message, CancellationToken cancellationToken)
    {
        await using var transaction = await transactions.LockAccountAsync(message.AccountId, cancellationToken);
        if (await deliveries.ExistsAsync(message.EventId, cancellationToken))
        {
            return null;
        }

        var account = await accounts.GetAsync(message.AccountId, cancellationToken);
        var methods = await credentials.GetLoginMethodsAsync(account.Id, cancellationToken);
        var googleOnly = methods is ["google"];
        var secret = "pwr_" + OpaqueTokenSecret.Create();
        var now = clock.GetUtcNow();
        var token = OneTimeToken.IssuePasswordReset(account.Id, OpaqueTokenSecret.Hash(secret), now);
        await tokens.ReplaceAsync(token, now, cancellationToken);

        // The recipient can use the link as soon as the mail sender accepts it.
        await unitOfWork.CommitAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);

        var url = links.ToWebUri($"/redefinir-senha?token={secret}");
        if (account.Role == "admin" && !methods.Contains("password"))
        {
            return new AccountEmail(message.EventId, account.Email, "Defina sua senha na InflueConnect",
                $"Abra o link abaixo para definir sua senha de administrador em até 1 hora.\n{url}", token.Id);
        }

        var instructions = googleOnly
            ? "Sua conta usa o Google. Você pode entrar com o Google ou abrir o link abaixo para definir uma senha em até 1 hora."
            : "Abra o link abaixo para redefinir sua senha em até 1 hora.";
        return new AccountEmail(
            message.EventId, account.Email, "Redefina sua senha na InflueConnect", $"{instructions}\n{url}", token.Id);
    }
}
