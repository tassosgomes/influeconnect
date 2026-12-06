using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Accounts.Application.Common;

public static class SessionErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "ACCOUNTS_INVALID_CREDENTIALS", "The email or password is invalid.");

    public static readonly Error InvalidRefreshToken = Error.Unauthorized(
        "ACCOUNTS_REFRESH_TOKEN_INVALID", "The refresh token is invalid or has expired.");

    public static readonly Error Unauthenticated = Error.Unauthorized(
        "ACCOUNTS_UNAUTHENTICATED", "Authentication is required.");

    public static readonly Error Suspended = Error.Forbidden(
        "ACCOUNTS_ACCOUNT_SUSPENDED", "Sua conta está suspensa. Fale com contato@influeconnect.com.br.");

    public static Error Blocked(TimeSpan retryAfter) => Error.TooManyRequests(
        "ACCOUNTS_TOO_MANY_ATTEMPTS", "Too many attempts. Try again later.", retryAfter);
}
