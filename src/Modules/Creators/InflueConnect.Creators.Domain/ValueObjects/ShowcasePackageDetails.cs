using InflueConnect.Creators.Domain.Validation;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed class ShowcasePackageDetails
{
    private const int MaximumPriceInCents = 100_000_000;

    private ShowcasePackageDetails(string title, string network, string description, int priceInCents)
    {
        Title = title;
        Network = network;
        Description = description;
        PriceInCents = priceInCents;
    }

    public string Title { get; }
    public string Network { get; }
    public string Description { get; }
    public int PriceInCents { get; }

    public static Result<ShowcasePackageDetails> Create(
        string? title, string? network, string? description, int? priceInCents)
    {
        title = title?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();

        ShowcaseTextValidation.ValidateLength(errors, "title", title, (3, 60));
        ShowcaseTextValidation.ValidateLength(errors, "description", description, (10, 500));
        var supportedNetwork = ShowcaseNetworkList.IsSupported(network);
        if (!supportedNetwork)
        {
            errors["network"] = ["Escolha uma rede vinculada à vitrine."];
        }

        if (priceInCents is not (>= 1 and <= MaximumPriceInCents))
        {
            errors["priceInCents"] = ["Informe um valor maior que zero e de até R$ 1.000.000."];
        }

        if (errors.Count > 0)
        {
            return Result.Failure<ShowcasePackageDetails>(Error.Validation(
                "CREATORS_VALIDATION_ERROR", "One or more package fields are invalid.") with { Errors = errors });
        }

        ShowcaseTextValidation.ValidateContact(errors, "title", title);
        ShowcaseTextValidation.ValidateContact(errors, "description", description);
        if (errors.Count > 0)
        {
            return Result.Failure<ShowcasePackageDetails>(Error.BusinessRule(
                "CREATORS_CONTACT_INFO_NOT_ALLOWED", "Contact information is not allowed in package text.")
                with { Errors = errors });
        }

        return Result.Success(new ShowcasePackageDetails(title, network!, description, priceInCents!.Value));
    }
}
