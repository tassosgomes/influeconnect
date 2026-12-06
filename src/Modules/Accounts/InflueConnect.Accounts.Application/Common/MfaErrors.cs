using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.Common;

internal static class MfaErrors
{
    public static readonly Error InvalidChallenge = Error.BusinessRule(
        "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED", "The second-factor challenge is invalid or has expired.");

    public static readonly Error InvalidCode = Error.Unauthorized(
        "ACCOUNTS_MFA_CODE_INVALID", "The authenticator code is invalid.");

    public static readonly Error AlreadyEnrolled = Error.BusinessRule(
        "ACCOUNTS_MFA_ALREADY_ENROLLED", "An authenticator is already set up for this account.");
}
