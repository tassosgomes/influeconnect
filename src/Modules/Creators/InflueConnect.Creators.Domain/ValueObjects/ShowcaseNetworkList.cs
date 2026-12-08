using System.Text.RegularExpressions;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.ValueObjects;

public sealed partial class ShowcaseNetworkList
{
    private const string Instagram = "instagram";
    private const string TikTok = "tiktok";
    private const int MaxHandleInputLength = 200;
    private const int MaxFollowers = 1_000_000_000;

    private ShowcaseNetworkList(IReadOnlyList<ShowcaseNetworkDetails> networks) => Networks = networks;

    internal IReadOnlyList<ShowcaseNetworkDetails> Networks { get; }

    public static Result<ShowcaseNetworkList> Create(IReadOnlyList<ShowcaseNetworkInput?>? input)
    {
        if (input is null || input.Count > 2)
        {
            return ValidationError("networks", "Envie até duas redes.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var networks = new List<ShowcaseNetworkDetails>(input.Count);
        for (var index = 0; index < input.Count; index++)
        {
            var item = input[index];
            var field = $"networks[{index}]";
            if (item is null || !IsSupported(item.Network))
            {
                return ValidationError($"{field}.network", "Escolha Instagram ou TikTok.");
            }

            if (!seen.Add(item.Network))
            {
                return Result.Failure<ShowcaseNetworkList>(
                    Error.BusinessRule("CREATORS_NETWORK_DUPLICATED", "Each network can be linked only once."));
            }

            if (item.DeclaredFollowers is not (>= 0 and <= MaxFollowers))
            {
                return ValidationError($"{field}.declaredFollowers", "Informe um número inteiro de 0 a 1 bilhão.");
            }

            if (item.Handle is null or { Length: 0 or > MaxHandleInputLength })
            {
                return ValidationError($"{field}.handle", "Informe um @ ou endereço de até 200 caracteres.");
            }

            var handle = NormalizeHandle(item.Network, item.Handle);
            if (handle is null)
            {
                return Result.Failure<ShowcaseNetworkList>(
                    Error.BusinessRule("CREATORS_HANDLE_INVALID", "The handle is invalid for this network.") with
                    {
                        Errors = new Dictionary<string, string[]>
                        {
                            [$"{field}.handle"] = ["Use letras, números, ponto e sublinhado."]
                        }
                    });
            }

            networks.Add(new ShowcaseNetworkDetails(item.Network, handle, item.DeclaredFollowers.Value));
        }

        return Result.Success(new ShowcaseNetworkList(networks));
    }

    internal static bool IsSupported([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? network)
        => network is Instagram or TikTok;

    private static string? NormalizeHandle(string network, string input)
    {
        var text = input.Trim();
        var profile = (network == Instagram ? InstagramProfile() : TikTokProfile()).Match(text);
        var handle = profile.Success ? profile.Groups[1].Value : (text.StartsWith('@') ? text[1..] : text);
        var length = handle.Length;
        var lengthIsValid = network == Instagram ? length is >= 1 and <= 30 : length is >= 2 and <= 24;
        return lengthIsValid && HandleCharacters().IsMatch(handle) ? handle.ToLowerInvariant() : null;
    }

    private static Result<ShowcaseNetworkList> ValidationError(string field, string message)
        => Result.Failure<ShowcaseNetworkList>(
            Error.Validation("CREATORS_VALIDATION_ERROR", "One or more network fields are invalid.") with
            {
                Errors = new Dictionary<string, string[]> { [field] = [message] }
            });

    [GeneratedRegex(@"\A(?i:(?:https://)?(?:www\.)?instagram\.com)/([A-Za-z0-9._]+)/?(?:\?\S*)?\z")]
    private static partial Regex InstagramProfile();

    [GeneratedRegex(@"\A(?i:(?:https://)?(?:www\.)?tiktok\.com)/@([A-Za-z0-9._]+)/?(?:\?\S*)?\z")]
    private static partial Regex TikTokProfile();

    [GeneratedRegex(@"\A[A-Za-z0-9._]+\z")]
    private static partial Regex HandleCharacters();
}
