using FluentValidation;

namespace InflueConnect.Accounts.Application.Common;

public sealed class RefreshTokenInputValidator : AbstractValidator<RefreshTokenInput>
{
    public RefreshTokenInputValidator()
        => RuleFor(input => input.RefreshToken).NotEmpty().MaximumLength(256).OverridePropertyName("refreshToken");
}
