using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Domain.Entities;

public sealed partial class Showcase
{
    public static Error PackageNotFound { get; } =
        Error.NotFound("CREATORS_PACKAGE_NOT_FOUND", "The package was not found.");

    private static readonly Error PackageNetworkNotLinked =
        Error.BusinessRule("CREATORS_PACKAGE_NETWORK_NOT_LINKED", "The network is not linked to the showcase.");

    public Result<ShowcasePackage> AddPackage(ShowcasePackageDetails details, DateTimeOffset now)
    {
        if (!_networks.Exists(network => network.Network == details.Network))
        {
            return Result.Failure<ShowcasePackage>(PackageNetworkNotLinked);
        }

        if (_packages.Count >= PackageLimit)
        {
            return Result.Failure<ShowcasePackage>(
                Error.BusinessRule("CREATORS_PACKAGE_LIMIT_REACHED", "The showcase has reached its package limit."));
        }

        if (ValidatePublishedMinimum(Minimum with { ActivePackage = true }) is { } error)
        {
            return Result.Failure<ShowcasePackage>(error);
        }

        var creationOrder = _packages.Count == 0 ? 1 : _packages.Max(item => item.CreationOrder) + 1;
        var package = ShowcasePackage.Create(details, creationOrder);
        _packages.Add(package);
        RecordEdit(now);
        return Result.Success(package);
    }

    public Result<ShowcasePackage> UpdatePackage(Guid packageId, ShowcasePackageDetails details, DateTimeOffset now)
    {
        var package = _packages.Find(item => item.Id == packageId);
        if (package is null)
        {
            return Result.Failure<ShowcasePackage>(PackageNotFound);
        }

        if (!_networks.Exists(network => network.Network == details.Network))
        {
            return Result.Failure<ShowcasePackage>(PackageNetworkNotLinked);
        }

        if (ValidatePublishedMinimum(Minimum) is { } error)
        {
            return Result.Failure<ShowcasePackage>(error);
        }

        if (package.Update(details))
        {
            RecordEdit(now);
        }

        return Result.Success(package);
    }

    public Result<ShowcasePackage> PausePackage(Guid packageId, DateTimeOffset now)
    {
        var package = _packages.Find(item => item.Id == packageId);
        if (package is null)
        {
            return Result.Failure<ShowcasePackage>(PackageNotFound);
        }

        if (package.IsActive)
        {
            if (ValidatePackageRemoval(package) is { } error)
            {
                return Result.Failure<ShowcasePackage>(error);
            }

            package.Pause();
            RecordEdit(now);
        }

        return Result.Success(package);
    }

    public Result<ShowcasePackage> ReactivatePackage(Guid packageId, DateTimeOffset now)
    {
        var package = _packages.Find(item => item.Id == packageId);
        if (package is null)
        {
            return Result.Failure<ShowcasePackage>(PackageNotFound);
        }

        if (ValidatePublishedMinimum(Minimum with { ActivePackage = true }) is { } error)
        {
            return Result.Failure<ShowcasePackage>(error);
        }

        if (!package.IsActive)
        {
            package.Reactivate();
            RecordEdit(now);
        }

        return Result.Success(package);
    }

    public Result<ShowcasePackage> DeletePackage(Guid packageId, DateTimeOffset now)
    {
        var package = _packages.Find(item => item.Id == packageId);
        if (package is null)
        {
            return Result.Failure<ShowcasePackage>(PackageNotFound);
        }

        if (ValidatePackageRemoval(package) is { } error)
        {
            return Result.Failure<ShowcasePackage>(error);
        }

        _packages.Remove(package);
        RecordEdit(now);
        return Result.Success(package);
    }

    private Error? ValidatePackageRemoval(ShowcasePackage target)
        => ValidatePublishedMinimum(Minimum with
        {
            ActivePackage = _packages.Exists(package => package != target && package.IsActive)
        });
}
