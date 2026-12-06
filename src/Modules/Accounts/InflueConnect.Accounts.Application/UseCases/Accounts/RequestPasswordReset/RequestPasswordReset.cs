using FluentValidation;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RequestPasswordReset;

public sealed class RequestPasswordReset(
    IValidator<RequestPasswordResetInput> validator,
    IAccountRepository accounts,
    IAccountsUnitOfWork unitOfWork,
    TimeProvider clock) : IRequestPasswordReset
{
    private static readonly TimeSpan MinimumResponseTime = TimeSpan.FromMilliseconds(100);

    public async Task<Result> ExecuteAsync(RequestPasswordResetInput input, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);
        var startedAt = clock.GetTimestamp();
        var account = await accounts.FindByEmailAsync(Account.NormalizeEmail(input.Email!), cancellationToken);
        if (account is not null)
        {
            account.RequestPasswordReset();
            await unitOfWork.CommitAsync(cancellationToken);
        }

        // Mask the usual latency of the outbox write on the path without an account.
        var remaining = MinimumResponseTime - clock.GetElapsedTime(startedAt);
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, cancellationToken);
        }

        return Result.Success();
    }
}
