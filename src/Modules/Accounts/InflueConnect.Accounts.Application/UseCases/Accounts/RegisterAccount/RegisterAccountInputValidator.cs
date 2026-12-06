using FluentValidation;
using InflueConnect.Accounts.Domain.ValueObjects;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RegisterAccount;

public sealed class RegisterAccountInputValidator : AbstractValidator<RegisterAccountInput>
{
    public RegisterAccountInputValidator()
    {
        RuleFor(input => input.Role)
            .Must(role => role is "advertiser" or "creator")
            .WithMessage("Choose advertiser or creator.")
            .OverridePropertyName("role");
        RuleFor(input => input.Name)
            .Must(name => name is { Length: <= 120 } && name.Trim().Length >= 2)
            .WithMessage("Name must contain between 2 and 120 characters.")
            .OverridePropertyName("name");
        RuleFor(input => input.Email)
            .NotEmpty().MaximumLength(EmailAddressFormat.MaximumLength)
            .Must(EmailAddressFormat.IsValid)
            .WithMessage("Provide a valid email address.")
            .OverridePropertyName("email");
        RuleFor(input => input.Password)
            .NotNull().MaximumLength(PasswordPolicy.MaximumLength)
            .OverridePropertyName("password");
        RuleFor(input => input.IsAdult)
            .NotNull()
            .OverridePropertyName("isAdult");
        RuleFor(input => input.AcceptedTermsVersion)
            .NotEmpty().MaximumLength(32)
            .OverridePropertyName("acceptedTermsVersion");
    }
}
