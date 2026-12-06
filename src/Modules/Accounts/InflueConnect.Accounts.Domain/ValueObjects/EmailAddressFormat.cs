using System.Text.RegularExpressions;

namespace InflueConnect.Accounts.Domain.ValueObjects;

/// <summary>
/// The only email format accepted by Accounts, shared by input validation and ASP.NET Core Identity.
/// It covers the ASCII mailbox of the contract's <c>format: email</c>, without quoted local parts or address literals.
/// </summary>
public static partial class EmailAddressFormat
{
    public const int MaximumLength = 254;

    public static bool IsValid(string? email)
        => email is { Length: <= MaximumLength } && Mailbox().IsMatch(email);

    [GeneratedRegex(
        @"\A[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Mailbox();
}
