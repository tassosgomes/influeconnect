using InflueConnect.Creators.Domain.ValueObjects;

namespace InflueConnect.Creators.Domain.Entities;

public sealed class ShowcasePackage
{
    private ShowcasePackage() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string Network { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int PriceInCents { get; private set; }
    public bool IsActive { get; private set; }
    public long CreationOrder { get; private set; }

    internal static ShowcasePackage Create(ShowcasePackageDetails details, long creationOrder)
    {
        var package = new ShowcasePackage { Id = Guid.CreateVersion7(), CreationOrder = creationOrder, IsActive = true };
        package.Update(details);
        return package;
    }

    internal bool Update(ShowcasePackageDetails details)
    {
        if (Title == details.Title && Network == details.Network && Description == details.Description
            && PriceInCents == details.PriceInCents)
        {
            return false;
        }

        Title = details.Title;
        Network = details.Network;
        Description = details.Description;
        PriceInCents = details.PriceInCents;
        return true;
    }

    internal void Pause() => IsActive = false;

    internal void Reactivate() => IsActive = true;
}
