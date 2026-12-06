using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class MfaAttempts(
    [FromKeyedServices(AccountsModuleExtensions.MfaAttemptCacheKey)] IMemoryCache cache,
    TimeProvider clock) : IMfaAttempts
{
    private const int FailureLimit = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private readonly Lock _sync = new();

    public TimeSpan? GetBlock(Guid accountId)
    {
        lock (_sync)
        {
            var now = clock.GetUtcNow();
            return cache.Get<AttemptWindow>(Key(accountId))?.BlockedUntil is { } until && until > now
                ? until - now
                : null;
        }
    }

    public void RecordFailure(Guid accountId)
    {
        lock (_sync)
        {
            var now = clock.GetUtcNow();
            var key = Key(accountId);
            var existing = cache.Get<AttemptWindow>(key);
            if (existing?.BlockedUntil > now)
            {
                return;
            }

            var attempts = existing is { BlockedUntil: null } ? existing : new AttemptWindow();
            attempts.Failures.RemoveAll(failure => now - failure >= Window);
            attempts.Failures.Add(now);
            if (attempts.Failures.Count == FailureLimit)
            {
                attempts.BlockedUntil = now.Add(Window);
            }

            cache.Set(key, attempts, new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(Window));
        }
    }

    public void Clear(Guid accountId)
    {
        lock (_sync)
        {
            cache.Remove(Key(accountId));
        }
    }

    private static string Key(Guid accountId) => $"accounts-mfa:{accountId}";

    private sealed class AttemptWindow
    {
        public List<DateTimeOffset> Failures { get; } = [];
        public DateTimeOffset? BlockedUntil { get; set; }
    }
}
