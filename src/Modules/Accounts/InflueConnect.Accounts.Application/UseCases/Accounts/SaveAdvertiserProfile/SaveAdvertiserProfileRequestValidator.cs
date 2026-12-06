using FluentValidation;
using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.SaveAdvertiserProfile;

public sealed class SaveAdvertiserProfileRequestValidator : AbstractValidator<SaveAdvertiserProfileRequest>
{
    public SaveAdvertiserProfileRequestValidator()
    {
        RuleFor(request => request.SegmentId).NotEmpty()
            .MaximumLength(AdvertiserSegment.IdMaxLength).Matches(@"\A[a-z0-9-]+\z");
        RuleFor(request => request.TargetRegion).NotNull();
        RuleFor(request => request.TargetRegion!.Scope).NotEmpty().When(request => request.TargetRegion is not null);
    }
}
