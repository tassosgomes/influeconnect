using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;
using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Creators.Domain.Entities;

public sealed partial class Showcase : AggregateRoot
{
    private const string Draft = "draft";

    private readonly List<ShowcaseNetwork> _networks = [];
    private readonly List<ShowcaseNiche> _niches = [];
    private readonly List<ShowcasePackage> _packages = [];
    private const int PackageLimit = 10;

    private const int MinFollowers = 1_000;
    private const int MicroFollowers = 10_000;
    private const int MaxFollowers = 100_000;

    private Showcase() { }

    public Guid AccountId { get; private set; }
    public string Status { get; private set; } = Draft;
    public string? PublicName { get; private set; }
    public string? Bio { get; private set; }
    public string? PhotoKey { get; private set; }
    public DateTimeOffset? PhotoUpdatedAt { get; private set; }
    public string? MunicipalityCode { get; private set; }
    public string? MainNicheId { get; private set; }
    public IReadOnlyList<ShowcaseNiche> Niches => _niches.AsReadOnly();
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<ShowcasePackage> Packages => _packages.AsReadOnly();
    public IReadOnlyList<ShowcaseNetwork> Networks => _networks.AsReadOnly();
    public IReadOnlyList<string> Missing => Minimum.GetMissing();

    public string? Size
    {
        get
        {
            var largest = _networks.Count == 0 ? 0 : _networks.Max(network => network.DeclaredFollowers);
            return GetSize(largest);
        }
    }

    public bool FollowersInRange => Size is not null;

    public Result ApplyPhoto(PhotoAttempt attempt, PhotoUpload upload, DateTimeOffset now)
    {
        if (ValidatePublishedMinimum(Minimum with { Photo = true }) is { } error)
        {
            return Result.Failure(error);
        }

        RaiseEvent(new ShowcasePhotoReplaced(PhotoKey, upload.Key));
        PhotoKey = attempt.Key;
        PhotoUpdatedAt = now;
        RecordEdit(now);
        upload.MarkUsed(now);
        return Result.Success();
    }

    public Result<bool> SaveProfile(ShowcaseProfile profile, DateTimeOffset now)
    {
        if (ValidatePublishedMinimum(Minimum with { PublicName = true, Bio = true }) is { } error)
        {
            return Result.Failure<bool>(error);
        }

        if (Status == Published && PublicName == profile.PublicName && Bio == profile.Bio)
        {
            return Result.Success(false);
        }

        PublicName = profile.PublicName;
        Bio = profile.Bio;
        RecordEdit(now);
        return Result.Success(true);
    }

    public Result<bool> SaveNetworks(ShowcaseNetworkList replacement, DateTimeOffset now, bool confirmPause = false)
    {
        if (ValidatePublishedMinimum(Minimum with { Network = replacement.Networks.Count > 0 }) is { } error)
        {
            return Result.Failure<bool>(error);
        }

        if (_packages.Any(package => replacement.Networks.All(item => item.Network != package.Network)))
        {
            return Result.Failure<bool>(Error.BusinessRule(
                "CREATORS_NETWORK_IN_USE", "The network is used by one or more packages."));
        }

        var pauseRequired = Status == Published
            && GetSize(replacement.Networks.Max(item => item.DeclaredFollowers)) is null;
        if (pauseRequired && !confirmPause)
        {
            return Result.Failure<bool>(Error.Conflict(
                "CREATORS_PAUSE_CONFIRMATION_REQUIRED", "Saving these networks will pause the showcase."));
        }

        var changed = ReplaceNetworks(replacement, now);
        if (pauseRequired)
        {
            return Pause(now);
        }

        if (changed)
        {
            RecordEdit(now);
        }

        return Result.Success(changed);
    }

    private static string? GetSize(int largest) => largest switch
    {
        >= MinFollowers and < MicroFollowers => "nano",
        >= MicroFollowers and <= MaxFollowers => "micro",
        _ => null
    };

    private bool ReplaceNetworks(ShowcaseNetworkList replacement, DateTimeOffset now)
    {
        var changed = false;
        foreach (var existing in _networks.ToArray())
        {
            if (replacement.Networks.All(item => item.Network != existing.Network))
            {
                _networks.Remove(existing);
                RaiseEvent(new ShowcaseNetworkChanged(Id, AccountId, existing.Network));
                changed = true;
            }
        }

        foreach (var details in replacement.Networks)
        {
            var existing = _networks.Find(item => item.Network == details.Network);
            if (existing is null)
            {
                _networks.Add(ShowcaseNetwork.Create(details, now));
            }
            else if (!existing.Matches(details))
            {
                existing.Update(details, now);
            }
            else
            {
                continue;
            }

            RaiseEvent(new ShowcaseNetworkChanged(Id, AccountId, details.Network));
            changed = true;
        }

        return changed;
    }

    public Result<bool> SavePositioning(
        ShowcasePositioning positioning, IReadOnlyList<Niche> catalog, DateTimeOffset now)
    {
        var existingIds = _niches.Select(niche => niche.NicheId).ToHashSet(StringComparer.Ordinal);
        var usableIds = catalog.Where(niche => niche.IsActive || existingIds.Contains(niche.Id))
            .Select(niche => niche.Id).ToHashSet(StringComparer.Ordinal);
        if (positioning.NicheIds.Any(id => !usableIds.Contains(id)))
        {
            return Result.Failure<bool>(
                Error.BusinessRule("CREATORS_NICHE_NOT_AVAILABLE", "The niche is not available."));
        }

        if (ValidatePublishedMinimum(Minimum with { BaseCity = true, MainNiche = true }) is { } error)
        {
            return Result.Failure<bool>(error);
        }

        if (MunicipalityCode == positioning.MunicipalityCode && MainNicheId == positioning.MainNicheId
            && existingIds.SetEquals(positioning.NicheIds))
        {
            return Result.Success(false);
        }

        _niches.RemoveAll(niche => !positioning.NicheIds.Contains(niche.NicheId, StringComparer.Ordinal));
        _niches.AddRange(positioning.NicheIds.Where(id => !existingIds.Contains(id)).Select(ShowcaseNiche.Create));
        MunicipalityCode = positioning.MunicipalityCode;
        MainNicheId = positioning.MainNicheId;
        RecordEdit(now);
        return Result.Success(true);
    }

    public static Showcase Start(Guid accountId, DateTimeOffset now) => new()
    {
        AccountId = accountId,
        CreatedAt = now,
        UpdatedAt = now
    };
}
