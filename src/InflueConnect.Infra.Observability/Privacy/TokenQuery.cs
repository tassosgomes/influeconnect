using Microsoft.AspNetCore.WebUtilities;

namespace InflueConnect.Infra.Observability.Privacy;

internal static class TokenQuery
{
    public static bool ContainsToken(string? query)
        => !string.IsNullOrEmpty(query) && QueryHelpers.ParseQuery(query).ContainsKey("token");

    public static string? ScrubUrl(string? url)
    {
        var separator = url?.IndexOf('?') ?? -1;
        return separator >= 0 && ContainsToken(url![separator..]) ? url[..separator] : url;
    }
}
