using AwesomeAssertions;
using InflueConnect.Creators.Domain.Entities;
using Xunit;

namespace InflueConnect.UnitTests.Creators.Entities;

[Trait("Unit", "Creators - Photo")]
public sealed class PhotoAttemptTest
{
    [Fact(DisplayName = nameof(StoresProcessedPhotoUnderCreatorsPhotosPrefix))]
    public void StoresProcessedPhotoUnderCreatorsPhotosPrefix()
    {
        var uploadId = Guid.CreateVersion7();

        var attempt = PhotoAttempt.Create(uploadId);

        attempt.Key.Should().Be($"creators/photos/{uploadId:N}/{attempt.Id:N}.webp");
    }
}
