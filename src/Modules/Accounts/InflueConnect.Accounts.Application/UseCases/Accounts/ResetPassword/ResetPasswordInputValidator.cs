using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ResetPassword;

public sealed class ResetPasswordInputValidator : AbstractValidator<ResetPasswordInput>
{
    public ResetPasswordInputValidator()
    {
        RuleFor(input => input.Token).NotEmpty().MaximumLength(256).OverridePropertyName("token");
        RuleFor(input => input.NewPassword).NotNull().OverridePropertyName("newPassword");
    }
}
