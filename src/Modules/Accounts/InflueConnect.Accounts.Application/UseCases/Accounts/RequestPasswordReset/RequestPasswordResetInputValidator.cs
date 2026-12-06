using FluentValidation;
using InflueConnect.Accounts.Domain.ValueObjects;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.RequestPasswordReset;

public sealed class RequestPasswordResetInputValidator : AbstractValidator<RequestPasswordResetInput>
{
    public RequestPasswordResetInputValidator()
    {
        RuleFor(input => input.Email)
            .NotEmpty().MaximumLength(EmailAddressFormat.MaximumLength)
            .Must(EmailAddressFormat.IsValid)
            .WithMessage("Provide a valid email address.")
            .OverridePropertyName("email");
    }
}
