using AwesomeAssertions;
using InflueConnect.Creators.Contracts.Events;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.ValueObjects;
using InflueConnect.SharedKernel.Results;
using Xunit;

namespace InflueConnect.UnitTests.Creators.Entities;

[Trait("Unit", "Creators - Published Minimum")]
public sealed class ShowcasePublishedMinimumTest
{
    [Fact(DisplayName = nameof(AllEditsKeepThePublishedShowcaseComplete))]
    public void AllEditsKeepThePublishedShowcaseComplete()
    {
        var now = DateTimeOffset.UtcNow;
        var showcase = Showcase.Start(Guid.CreateVersion7(), now);
        var niche = ActiveNiche();
        var original = CreatePackage("Vídeo local");
        showcase.SaveProfile(Profile("Vitrine de teste"), now).IsSuccess.Should().BeTrue();
        ApplyPhoto(showcase, now).IsSuccess.Should().BeTrue();
        showcase.SaveNetworks(Networks(12_000), now).IsSuccess.Should().BeTrue();
        showcase.SavePositioning(Positioning("3304557"), [niche], now).IsSuccess.Should().BeTrue();
        var last = showcase.AddPackage(original, now).Value;
        showcase.Publish(now).Value.Should().BeTrue();

        var later = now.AddMinutes(1);
        void CheckEdit(Result result)
        {
            result.IsSuccess.Should().BeTrue();
            showcase.Status.Should().Be("published");
            showcase.Missing.Should().BeEmpty();
            showcase.FollowersInRange.Should().BeTrue();
        }

        CheckEdit(showcase.SaveProfile(Profile("Outra vitrine"), later));
        CheckEdit(ApplyPhoto(showcase, later));
        CheckEdit(showcase.SaveNetworks(Networks(100_000), later));
        CheckEdit(showcase.SavePositioning(Positioning("3550308"), [niche], later));
        CheckEdit(showcase.SaveMediaKit([new("Comércio local", "instagram.com/p/ABC")], null, later));
        var added = showcase.AddPackage(CreatePackage("Segundo vídeo"), later);
        CheckEdit(added);
        CheckEdit(showcase.UpdatePackage(added.Value.Id, original, later));
        CheckEdit(showcase.PausePackage(added.Value.Id, later));
        CheckEdit(showcase.ReactivatePackage(added.Value.Id, later));
        CheckEdit(showcase.PausePackage(added.Value.Id, later));

        showcase.ClearEvents();
        var rejectedAt = later.AddMinutes(1);
        AssertMinimum(showcase.PausePackage(last.Id, rejectedAt), "activePackage");
        AssertMinimum(showcase.DeletePackage(last.Id, rejectedAt), "activePackage");
        AssertMinimum(showcase.SaveNetworks(ShowcaseNetworkList.Create([]).Value, rejectedAt, confirmPause: true), "network");
        showcase.SaveNetworks(Networks(999), rejectedAt).Error.Code.Should().Be("CREATORS_PAUSE_CONFIRMATION_REQUIRED");
        showcase.Publish(rejectedAt).Value.Should().BeFalse();
        showcase.Status.Should().Be("published");
        showcase.Missing.Should().BeEmpty();
        showcase.Networks.Should().ContainSingle().Which.DeclaredFollowers.Should().Be(100_000);
        showcase.Packages.Should().HaveCount(2);
        last.IsActive.Should().BeTrue();
        showcase.UpdatedAt.Should().Be(later);
        showcase.Events.Should().BeEmpty();

        CheckEdit(showcase.DeletePackage(added.Value.Id, later));
        showcase.ClearEvents();
        showcase.SaveNetworks(Networks(999), rejectedAt, confirmPause: true).Value.Should().BeTrue();
        showcase.Status.Should().Be("paused");
        showcase.Networks.Should().ContainSingle().Which.DeclaredFollowers.Should().Be(999);
        showcase.Events.Select(item => item.GetType()).Should().Equal(typeof(ShowcaseNetworkChanged), typeof(ShowcasePaused));
        showcase.Publish(rejectedAt).Error.Code.Should().Be("CREATORS_FOLLOWERS_OUT_OF_RANGE");

        showcase.SaveNetworks(Networks(1_000), rejectedAt).Value.Should().BeTrue();
        showcase.Publish(rejectedAt).Value.Should().BeTrue();
        showcase.Pause(rejectedAt).Value.Should().BeTrue();
        showcase.DeletePackage(last.Id, rejectedAt).IsSuccess.Should().BeTrue();
        showcase.SaveNetworks(ShowcaseNetworkList.Create([]).Value, rejectedAt).Value.Should().BeTrue();
        showcase.Missing.Should().Equal("network", "activePackage");
    }

    private static void AssertMinimum(Result result, string missing)
    {
        result.Error.Code.Should().Be("CREATORS_PUBLISHED_MINIMUM_REQUIRED");
        result.Error.Missing.Should().Equal(missing);
    }

    private static Result ApplyPhoto(Showcase showcase, DateTimeOffset now)
    {
        var upload = PhotoUpload.Create(showcase.Id, "image/jpeg", 1050, now);
        return showcase.ApplyPhoto(PhotoAttempt.Create(upload.Id), upload, now);
    }

    private static ShowcaseProfile Profile(string name)
        => ShowcaseProfile.Create(name, "Mostro o comércio e os passeios da cidade.").Value;

    private static ShowcasePositioning Positioning(string city)
        => ShowcasePositioning.Create(city, ["food"], "food").Value;

    private static ShowcasePackageDetails CreatePackage(string title)
        => ShowcasePackageDetails.Create(title, "instagram", "Gravo e edito um vídeo.", 35_000).Value;

    private static ShowcaseNetworkList Networks(int followers)
        => ShowcaseNetworkList.Create([new("instagram", "creator", followers)]).Value;

    private static Niche ActiveNiche()
    {
        // The catalog is normally hydrated by EF from the seeded niches.
        var niche = (Niche)Activator.CreateInstance(typeof(Niche), nonPublic: true)!;
        typeof(Niche).GetProperty(nameof(Niche.Id))!.SetValue(niche, "food");
        typeof(Niche).GetProperty(nameof(Niche.IsActive))!.SetValue(niche, true);
        return niche;
    }
}
