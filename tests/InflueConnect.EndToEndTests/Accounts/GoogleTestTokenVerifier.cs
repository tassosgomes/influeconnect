using System.Collections.Concurrent;
using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.EndToEndTests.Accounts;

internal sealed class GoogleTestTokenVerifier : IGoogleIdTokenVerifier
{
    public ConcurrentDictionary<string, VerifiedGoogleIdentity> Tokens { get; } = new();

    public Task<VerifiedGoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Tokens.GetValueOrDefault(idToken));
    }
}
