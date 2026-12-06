namespace InflueConnect.Accounts.Application.Interfaces;

public interface IGoogleIdTokenVerifier
{
    Task<VerifiedGoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken);
}
