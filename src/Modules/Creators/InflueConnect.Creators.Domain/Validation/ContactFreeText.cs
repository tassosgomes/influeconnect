using System.Text.RegularExpressions;

namespace InflueConnect.Creators.Domain.Validation;

public static partial class ContactFreeText
{
    private const string Word = @"[\p{L}\p{N}](?:[\p{L}\p{N}-]{0,61}[\p{L}\p{N}])?";
    private const string Domain = Word + @"(?:\." + Word + @")*";
    private const string Email = @"(?<![\p{L}\p{N}_.%+@-])[\p{L}\p{N}_.%+-]+@" + Domain + @"\.\p{L}{2,63}";
    private const string ExplicitSite = @"(?<![\p{L}\p{N}_])(?:https?://|www\.)[^\s<>""“”]+";
    private const string BareSite = @"(?<![\p{L}\p{N}_.@-])" + Domain
        + @"\.(?:com|br|net|org|me|link|bio|app|io|site|online|shop|store)";
    private const string DomainEnd = @"(?![\p{L}\p{N}_-]|\.[\p{L}\p{N}])";
    private const string SitePath = @"(?:[/?#][^\s<>""“”]*)?";
    private const string Separator = @"[\p{Zs}.-]*";
    private const string AreaCode = @"(?:\+55" + Separator + @")?(?:\([0-9]{2}\)|[0-9]{2})" + Separator;
    private const string Phone = @"(?<![\p{L}\p{N}])(?:" + AreaCode + @"[0-9]{4,5}|9"
        + Separator + @"[0-9]{4})" + Separator + @"[0-9]{4}(?![\p{L}\p{N}])";

    public static string? FindContact(string text)
    {
        var match = ContactPattern().Match(text);
        return match.Success ? match.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}') : null;
    }

    [GeneratedRegex(Email + DomainEnd + "|" + ExplicitSite + "|" + BareSite + DomainEnd + SitePath + "|" + Phone,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ContactPattern();
}
