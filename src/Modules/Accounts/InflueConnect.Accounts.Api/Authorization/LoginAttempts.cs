using System.Security.Cryptography;
using System.Text;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class LoginAttempts(IMemoryCache cache, TimeProvider clock) : ILoginAttempts
{
    private const int FailureLimit = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private readonly Lock _sync = new();

    public TimeSpan? GetBlock(string normalizedEmail)
    {
        var key = Key(normalizedEmail);
        lock (_sync)
        {
            return cache.TryGetValue<AttemptWindow>(key, out var attempts)
                ? Remaining(attempts!, clock.GetUtcNow())
                : null;
        }
    }

    public TimeSpan? Complete(string normalizedEmail, bool validCredentials)
    {
        var key = Key(normalizedEmail);
        lock (_sync)
        {
            var now = clock.GetUtcNow();
            if (cache.TryGetValue<AttemptWindow>(key, out var existing)
                && Remaining(existing!, now) is { } remaining)
            {
                return remaining;
            }

            if (validCredentials)
            {
                cache.Remove(key);
                return null;
            }

            var attempts = existing is { BlockedUntil: null } ? existing : new AttemptWindow();
            attempts.Failures.RemoveAll(failure => now - failure >= Window);
            attempts.Failures.Add(now);
            if (attempts.Failures.Count == FailureLimit)
            {
                attempts.BlockedUntil = now.Add(Window);
            }

            cache.Set(key, attempts, Window);
            return null;
        }
    }

    public void Clear(string normalizedEmail)
    {
        var key = Key(normalizedEmail);
        lock (_sync)
        {
            cache.Remove(key);
        }
    }

    private static string Key(string email)
        => "accounts-login:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email)));

    private static TimeSpan? Remaining(AttemptWindow attempts, DateTimeOffset now)
        => attempts.BlockedUntil > now ? attempts.BlockedUntil - now : null;

    private sealed class AttemptWindow
    {
        public List<DateTimeOffset> Failures { get; } = [];
        public DateTimeOffset? BlockedUntil { get; set; }
    }
}
