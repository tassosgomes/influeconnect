using System.Security.Cryptography;
using System.Text;
using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class LoginAttempts(
    [FromKeyedServices(AccountsModuleExtensions.LoginAttemptCacheKey)] IMemoryCache cache,
    [FromKeyedServices(AccountsModuleExtensions.LoginResetCacheKey)] IMemoryCache resets,
    TimeProvider clock) : ILoginAttempts
{
    private const int FailureLimit = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private readonly Lock _sync = new();
    private long _resets;

    public TimeSpan? GetBlock(string normalizedEmail, string origin)
    {
        var key = Key(normalizedEmail, origin);
        lock (_sync)
        {
            var now = clock.GetUtcNow();
            return Current(key, normalizedEmail) is { } attempts ? Remaining(attempts, now) : null;
        }
    }

    public TimeSpan? Complete(string normalizedEmail, string origin, bool validCredentials)
    {
        var key = Key(normalizedEmail, origin);
        lock (_sync)
        {
            var now = clock.GetUtcNow();
            var existing = Current(key, normalizedEmail);
            if (existing is not null && Remaining(existing, now) is { } remaining)
            {
                return remaining;
            }

            if (validCredentials)
            {
                cache.Remove(key);
                return null;
            }

            var attempts = existing is { BlockedUntil: null } ? existing : new AttemptWindow { Reset = ResetOf(normalizedEmail) };
            attempts.Failures.RemoveAll(failure => now - failure >= Window);
            attempts.Failures.Add(now);
            if (attempts.Failures.Count == FailureLimit)
            {
                attempts.BlockedUntil = now.Add(Window);
            }

            cache.Set(key, attempts, new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(Window));
            return null;
        }
    }

    public void Clear(string normalizedEmail)
    {
        // Reset markers live in a separate cache so saturating public login failures cannot drop Clear().
        lock (_sync)
        {
            resets.Set(ResetKey(normalizedEmail), ++_resets,
                new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(Window));
        }
    }

    private AttemptWindow? Current(string key, string email)
    {
        if (!cache.TryGetValue<AttemptWindow>(key, out var attempts))
        {
            return null;
        }

        if (attempts!.Reset < ResetOf(email))
        {
            cache.Remove(key);
            return null;
        }

        return attempts;
    }

    private long ResetOf(string email) => resets.TryGetValue<long>(ResetKey(email), out var reset) ? reset : 0;

    private static string ResetKey(string email) => "accounts-login-reset:" + Hash(email);

    private static string Key(string email, string origin) => "accounts-login:" + Hash(email) + ":" + Hash(origin);

    private static string Hash(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static TimeSpan? Remaining(AttemptWindow attempts, DateTimeOffset now)
        => attempts.BlockedUntil > now ? attempts.BlockedUntil - now : null;

    private sealed class AttemptWindow
    {
        public List<DateTimeOffset> Failures { get; } = [];
        public DateTimeOffset? BlockedUntil { get; set; }
        public long Reset { get; init; }
    }
}
