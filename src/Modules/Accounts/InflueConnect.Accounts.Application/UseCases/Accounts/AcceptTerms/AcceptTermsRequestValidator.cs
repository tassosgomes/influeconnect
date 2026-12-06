using FluentValidation;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.AcceptTerms;

public sealed class AcceptTermsRequestValidator : AbstractValidator<AcceptTermsRequest>
{
    public AcceptTermsRequestValidator()
    {
        RuleFor(request => request.Version).NotEmpty().MaximumLength(32).OverridePropertyName("version");
    }
}
