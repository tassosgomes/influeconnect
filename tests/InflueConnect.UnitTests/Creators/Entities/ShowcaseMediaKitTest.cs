using AwesomeAssertions;
using InflueConnect.Creators.Domain.Entities;
using Xunit;

namespace InflueConnect.UnitTests.Creators.Entities;

[Trait("Unit", "Creators - MediaKit")]
public sealed class ShowcaseMediaKitTest
{
    [Fact(DisplayName = nameof(EquivalentSubmissionsKeepTheTimestamp))]
    public void EquivalentSubmissionsKeepTheTimestamp()
    {
        var now = DateTimeOffset.UnixEpoch;
        var later = now.AddMinutes(1);
        var showcase = Showcase.Start(Guid.CreateVersion7(), now);
        showcase.SaveMediaKit([new("Comércio local", "instagram.com/p/ABC?origem=um")], null, now).Value.Should().BeTrue();
        showcase.SaveMediaKit([new(" Comércio local ", "https://instagram.com/p/ABC?origem=dois")], null, later)
            .Value.Should().BeFalse();
        showcase.UpdatedAt.Should().Be(now);

        showcase.SaveMediaKit([], new([], null, []), later).Value.Should().BeTrue();
        showcase.MediaKit.Should().BeNull();
        showcase.UpdatedAt.Should().Be(later);
    }
}
