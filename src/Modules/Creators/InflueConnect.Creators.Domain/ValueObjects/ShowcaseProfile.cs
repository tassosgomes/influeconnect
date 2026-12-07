using InflueConnect.Creators.Domain.Validation;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed class ShowcaseProfile
{
    private ShowcaseProfile(string publicName, string bio)
    {
        PublicName = publicName;
        Bio = bio;
    }

    public string PublicName { get; }
    public string Bio { get; }

    public static Result<ShowcaseProfile> Create(string? publicName, string? bio)
    {
        var name = publicName?.Trim() ?? string.Empty;
        var description = bio?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();

        ValidateLength(errors, "publicName", name, (2, 60));
        ValidateLength(errors, "bio", description, (20, 300));
        if (errors.Count > 0)
        {
            return Result.Failure<ShowcaseProfile>(Error.Validation(
                "CREATORS_VALIDATION_ERROR", "One or more profile fields are invalid.") with { Errors = errors });
        }

        ValidateContact(errors, "publicName", name);
        ValidateContact(errors, "bio", description);
        if (errors.Count > 0)
        {
            return Result.Failure<ShowcaseProfile>(Error.BusinessRule(
                "CREATORS_CONTACT_INFO_NOT_ALLOWED", "Contact information is not allowed in profile text.")
                with { Errors = errors });
        }

        return Result.Success(new ShowcaseProfile(name, description));
    }

    private static void ValidateLength(
        Dictionary<string, string[]> errors, string field, string text, (int Min, int Max) limits)
    {
        var length = GraphemeCounter.Count(text);
        if (length < limits.Min || length > limits.Max)
        {
            errors[field] = [$"Use entre {limits.Min} e {limits.Max} caracteres."];
        }
        else if (text.Contains('\0', StringComparison.Ordinal))
        {
            errors[field] = ["Remova os caracteres inválidos."];
        }
    }

    private static void ValidateContact(Dictionary<string, string[]> errors, string field, string text)
    {
        if (ContactFreeText.FindContact(text) is { } contact)
        {
            errors[field] = [$"Remova \"{contact}\"."];
        }
    }
}
