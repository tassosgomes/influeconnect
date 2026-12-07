using InflueConnect.Accounts.Contracts;
using InflueConnect.Api.Authorization;
using Microsoft.AspNetCore.Diagnostics;

namespace InflueConnect.Api.ExceptionHandlers;

internal sealed record ErrorCodeMetadata(string Prefix)
{
    public static string For(HttpContext context, string code)
    {
        if (code is AccountGate.SuspendedCode or AccountGate.TermsRequiredCode or AccountAccessState.EmailNotConfirmedCode)
        {
            return code;
        }

        var endpoint = context.GetEndpoint() ?? context.Features.Get<IExceptionHandlerFeature>()?.Endpoint;
        var prefix = endpoint?.Metadata.GetMetadata<ErrorCodeMetadata>()?.Prefix ?? "API";
        return code.StartsWith($"{prefix}_", StringComparison.Ordinal) ? code : $"{prefix}_{code}";
    }
}
