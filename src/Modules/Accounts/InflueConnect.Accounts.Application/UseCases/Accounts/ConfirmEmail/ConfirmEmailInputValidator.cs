using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ConfirmEmail;

public sealed class ConfirmEmailInputValidator : AbstractValidator<ConfirmEmailInput>
{
    public ConfirmEmailInputValidator()
    {
        RuleFor(input => input.Token).NotEmpty().MaximumLength(256).OverridePropertyName("token");
    }
}
