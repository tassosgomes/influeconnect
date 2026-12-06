using FluentValidation;
using InflueConnect.Accounts.Domain.ValueObjects;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ProvisionAdmin;

public sealed class ProvisionAdminInputValidator : AbstractValidator<ProvisionAdminInput>
{
    public ProvisionAdminInputValidator()
    {
        RuleFor(input => input.Email).NotEmpty().MaximumLength(EmailAddressFormat.MaximumLength)
            .Must(EmailAddressFormat.IsValid);
        RuleFor(input => input.Name).Must(name => name is { Length: <= 120 }
            && name.Trim().Length >= 2 && !name.Any(char.IsControl));
    }
}
