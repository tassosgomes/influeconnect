using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.Common;

internal static class SignupErrors
{
    public static readonly Error AdultDeclarationRequired = Error.BusinessRule(
        "ACCOUNTS_ADULT_DECLARATION_REQUIRED", "Declare that you are at least 18.");

    public static readonly Error TermsVersionOutdated = Error.BusinessRule(
        "ACCOUNTS_TERMS_VERSION_OUTDATED", "Accept the current terms.");
}
