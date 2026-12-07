using Microsoft.AspNetCore.WebUtilities;

namespace InflueConnect.Infra.Observability.Privacy;

internal static class SensitiveQuery
{
    public static bool ContainsSensitiveValue(string? query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return false;
        }

        var parameters = QueryHelpers.ParseQuery(query);
        return parameters.ContainsKey("token") || parameters.ContainsKey("email")
            || parameters.ContainsKey("X-Amz-Signature") || parameters.ContainsKey("X-Amz-Credential");
    }

    public static string? ScrubUrl(string? url)
    {
        var separator = url?.IndexOf('?') ?? -1;
        return separator >= 0 && ContainsSensitiveValue(url![separator..]) ? url[..separator] : url;
    }
}
