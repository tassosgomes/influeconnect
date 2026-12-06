using FluentValidation;
using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.ListAccountsAdmin;

public sealed class ListAccountsAdminInputValidator : AbstractValidator<AdminAccountFilters>
{
    public ListAccountsAdminInputValidator()
    {
        RuleFor(filters => filters.Page).GreaterThan(0).OverridePropertyName("_page");
        RuleFor(filters => filters.Size).InclusiveBetween(1, 100).OverridePropertyName("_size");
        RuleFor(filters => filters.Role).Must(role => role is null or "advertiser" or "creator" or "admin")
            .WithMessage("Provide a valid account role.").OverridePropertyName("role");
        RuleFor(filters => filters.Status).Must(status => status is null or "active" or "suspended")
            .WithMessage("Provide a valid account status.").OverridePropertyName("status");
        RuleFor(filters => filters.Email).MaximumLength(254).OverridePropertyName("email");
    }
}
