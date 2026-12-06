using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetCurrentAccount;

public sealed class GetCurrentAccount(
    IAccountRepository accounts, ITermsVersions terms, IPasswordCredentials credentials,
    AdvertiserProfileReader profiles) : IGetCurrentAccount
{
    public async Task<Result<CurrentAccountOutput>> ExecuteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdWithTermsAsync(accountId, cancellationToken);
        if (account is null)
        {
            return Result<CurrentAccountOutput>.Failure(SessionErrors.Unauthenticated);
        }

        var current = await terms.GetCurrentAsync(cancellationToken);
        var accepted = AccountAccess.LatestAcceptance(account)!;
        var methods = await credentials.GetLoginMethodsAsync(accountId, cancellationToken);
        var profile = account.AdvertiserProfile is { } savedProfile
            ? await profiles.ReadAsync(savedProfile, cancellationToken)
            : null;

        return Result<CurrentAccountOutput>.Success(new CurrentAccountOutput(
            account.Id, account.Role, account.Name, account.Email, account.EmailConfirmed, methods,
            new(accepted.Version, accepted.AcceptedAt, current.Version, accepted.Version == current.Version),
            account.CreatedAt, profile));
    }
}
