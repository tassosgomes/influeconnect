using FluentValidation;
using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Common;

public sealed class AdminActionRequestValidator : AbstractValidator<AdminActionRequest>
{
    public AdminActionRequestValidator()
    {
        RuleFor(request => request.Reason)
            .Must(reason => reason is { Length: <= AdminAction.ReasonMaximumLength }
                            && reason.Trim().Length >= AdminAction.ReasonMinimumLength)
            .WithMessage("Provide a reason between 5 and 500 characters.")
            .OverridePropertyName("reason");
    }
}
