using System.Text.RegularExpressions;
using InflueConnect.Creators.Domain.Validation;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed partial record ShowcaseWork(string Title, string Url, string Network)
{
    private const int MaxUrlLength = 500;

    internal static Result<ShowcaseWork> Create(ShowcaseWorkInput? input, int index)
    {
        var prefix = $"works[{index}]";
        var title = input?.Title?.Trim() ?? "";
        var url = input?.Url?.Trim();
        var errors = new Dictionary<string, string[]>();
        ShowcaseTextValidation.ValidateLength(errors, $"{prefix}.title", title, (3, 80));
        if (url is not { Length: >= 1 and <= MaxUrlLength })
        {
            errors[$"{prefix}.url"] = [$"Informe um link de até {MaxUrlLength} caracteres."];
        }

        if (errors.Count > 0)
        {
            return Result.Failure<ShowcaseWork>(
                Error.Validation("CREATORS_VALIDATION_ERROR", "One or more work fields are invalid.") with { Errors = errors });
        }

        ShowcaseTextValidation.ValidateContact(errors, $"{prefix}.title", title);
        if (errors.Count > 0)
        {
            return Result.Failure<ShowcaseWork>(Error.BusinessRule(
                "CREATORS_CONTACT_INFO_NOT_ALLOWED", "Contact information is not allowed.") with { Errors = errors });
        }

        var match = SharedUrlPattern().Match(url!);
        var host = match.Groups["host"].Value.ToLowerInvariant();
        var path = match.Groups["path"].Value;
        var network = host switch
        {
            "instagram.com" or "www.instagram.com" when InstagramPath().IsMatch(path) => "instagram",
            "tiktok.com" or "www.tiktok.com" when TikTokPath().IsMatch(path) => "tiktok",
            "vm.tiktok.com" or "vt.tiktok.com" when ShortTikTokPath().IsMatch(path) => "tiktok",
            _ => null
        };

        var canonical = $"https://{host}{path}";
        if (network is null || canonical.Length > MaxUrlLength)
        {
            errors[$"{prefix}.url"] = ["Use o link de uma publicação, como instagram.com/reel/... ou tiktok.com/@voce/video/..."];
            return Result.Failure<ShowcaseWork>(Error.BusinessRule(
                "CREATORS_WORK_URL_NOT_SUPPORTED", "The link is not a supported publication.") with { Errors = errors });
        }

        return Result.Success(new ShowcaseWork(title, canonical, network));
    }

    // Check the raw host and path before a URI parser can remove a default port or normalize dot segments.
    [GeneratedRegex(@"\A(?:(?i:https)://)?(?<host>[a-zA-Z0-9.-]+)(?<path>/[^?#\s\\]*)(?:\?[^#\s\\]*)?(?:\#[^\s\\]*)?\z")]
    private static partial Regex SharedUrlPattern();

    [GeneratedRegex(@"\A/(?:[a-zA-Z0-9_][a-zA-Z0-9_.]*/)?(?:p|reel|reels|tv)/[a-zA-Z0-9_-]+/?\z")]
    private static partial Regex InstagramPath();

    [GeneratedRegex(@"\A/(?:@[a-zA-Z0-9_][a-zA-Z0-9_.]*/(?:video|photo)|t)/[a-zA-Z0-9_-]+/?\z")]
    private static partial Regex TikTokPath();

    [GeneratedRegex(@"\A/[a-zA-Z0-9_-]+/?\z")]
    private static partial Regex ShortTikTokPath();
}
