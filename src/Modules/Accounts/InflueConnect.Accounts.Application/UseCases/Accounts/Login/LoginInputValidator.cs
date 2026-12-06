using FluentValidation;
using InflueConnect.Accounts.Domain.ValueObjects;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Login;

public sealed class LoginInputValidator : AbstractValidator<LoginInput>
{
    public LoginInputValidator()
    {
        RuleFor(input => input.Email)
            .Must(EmailAddressFormat.IsValid)
            .WithMessage("Enter a valid email address.")
            .OverridePropertyName("email");
        RuleFor(input => input.Password).NotNull().MaximumLength(128).OverridePropertyName("password");
    }
}
