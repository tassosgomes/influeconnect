using AwesomeAssertions;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.ValueObjects;
using Xunit;

namespace InflueConnect.UnitTests.Creators.Entities;

[Trait("Unit", "Creators - Networks")]
public sealed class ShowcaseTest
{
    [Theory(DisplayName = nameof(ClassifiesTheLargestNetworkAtTheInclusiveThresholds))]
    [InlineData(999, null)]
    [InlineData(1_000, "nano")]
    [InlineData(9_999, "nano")]
    [InlineData(10_000, "micro")]
    [InlineData(100_000, "micro")]
    [InlineData(100_001, null)]
    public void ClassifiesTheLargestNetworkAtTheInclusiveThresholds(int followerCount, string? expectedSize)
    {
        var now = DateTimeOffset.UnixEpoch;
        var showcase = Showcase.Start(Guid.CreateVersion7(), now);
        var profiles = ShowcaseNetworkList.Create([
            new("instagram", "creator", followerCount),
            new("tiktok", "creator", 600),
        ]);

        showcase.SaveNetworks(profiles.Value, now).Value.Should().BeTrue();
        showcase.Size.Should().Be(expectedSize);
        showcase.FollowersInRange.Should().Be(expectedSize is not null);
    }
}
