using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.VerifyMfa;

public sealed class VerifyMfaInputValidator : AbstractValidator<VerifyMfaInput>
{
    public VerifyMfaInputValidator()
    {
        RuleFor(input => input.ChallengeToken).NotEmpty().MaximumLength(256).OverridePropertyName("challengeToken");
        RuleFor(input => input.Code).Matches("^[0-9]{6}\\z").NotEmpty().OverridePropertyName("code");
    }
}
