namespace InflueConnect.Accounts.Domain.ValueObjects;

public static class PasswordPolicy
{
    public const int MinimumLength = 8;
    public const int MaximumLength = 128;

    public static bool IsSatisfiedBy(string password, string email)
        => password.Length is >= MinimumLength and <= MaximumLength
            && !string.Equals(password, email, StringComparison.OrdinalIgnoreCase);
}
