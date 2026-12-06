using FluentValidation;
using InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;
using InflueConnect.SharedKernel.Results;
using Microsoft.Extensions.DependencyInjection;

namespace InflueConnect.Accounts.Api.Extensions;

public static class AccountsProvisioningExtensions
{
    public static async Task<Result> ProvisionAdministratorAsync(
        this IServiceProvider services, string email, string name, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IProvisionAdmin>();
        try
        {
            return await useCase.ExecuteAsync(new(email, name), cancellationToken);
        }
        catch (ValidationException)
        {
            return Result.Failure(Error.Validation("ACCOUNTS_VALIDATION_ERROR",
                "Administrator provisioning requires a valid email and name."));
        }
    }
}
