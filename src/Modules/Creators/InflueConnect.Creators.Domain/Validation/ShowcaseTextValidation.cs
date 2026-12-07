namespace InflueConnect.Creators.Domain.Validation;

internal static class ShowcaseTextValidation
{
    public static void ValidateLength(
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

    public static void ValidateContact(Dictionary<string, string[]> errors, string field, string text)
    {
        if (ContactFreeText.FindContact(text) is { } contact)
        {
            errors[field] = [$"Remova \"{contact}\"."];
        }
    }
}
