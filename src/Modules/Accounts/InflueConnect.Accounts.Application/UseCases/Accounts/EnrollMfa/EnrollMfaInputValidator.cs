using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.EnrollMfa;

public sealed class EnrollMfaInputValidator : AbstractValidator<EnrollMfaInput>
{
    public EnrollMfaInputValidator()
    {
        RuleFor(input => input.ChallengeToken).NotEmpty().MaximumLength(256).OverridePropertyName("challengeToken");
    }
}
