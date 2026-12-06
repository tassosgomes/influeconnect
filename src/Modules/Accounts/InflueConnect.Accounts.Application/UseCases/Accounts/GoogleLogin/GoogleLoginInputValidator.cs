using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GoogleLogin;

public sealed class GoogleLoginInputValidator : AbstractValidator<GoogleLoginInput>
{
    public GoogleLoginInputValidator()
    {
        RuleFor(input => input.IdToken).NotNull().MaximumLength(4096).OverridePropertyName("idToken");
        When(input => input.Signup is not null, () =>
        {
            RuleFor(input => input.Signup!.Role)
                .Must(role => role is "advertiser" or "creator")
                .WithMessage("Choose advertiser or creator.")
                .OverridePropertyName("signup.role");
            RuleFor(input => input.Signup!.IsAdult).NotNull().OverridePropertyName("signup.isAdult");
            RuleFor(input => input.Signup!.AcceptedTermsVersion)
                .NotEmpty().MaximumLength(32).OverridePropertyName("signup.acceptedTermsVersion");
        });
    }
}
