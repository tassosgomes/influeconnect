using AwesomeAssertions;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.SharedKernel.Exceptions;
using Xunit;

namespace InflueConnect.UnitTests.Accounts.ValueObjects;

public sealed class TargetRegionTest
{
    [Theory(DisplayName = nameof(AcceptsCoherentScopes))]
    [Trait("Unit", "Accounts - TargetRegion")]
    [InlineData("national", null, null)]
    [InlineData("state", "RJ", null)]
    [InlineData("municipality", "RJ", "3304557")]
    public void AcceptsCoherentScopes(string scope, string? stateCode, string? municipalityCode)
    {
        var region = TargetRegion.Create(scope, stateCode, municipalityCode);
        region.Scope.Should().Be(scope);
        region.StateCode.Should().Be(stateCode);
        region.MunicipalityCode.Should().Be(municipalityCode);
    }

    [Theory(DisplayName = nameof(RejectsIncoherentScopes))]
    [Trait("Unit", "Accounts - TargetRegion")]
    [InlineData(null, null, null)]
    [InlineData("local", null, null)]
    [InlineData("national", "RJ", null)]
    [InlineData("national", null, "3304557")]
    [InlineData("state", null, null)]
    [InlineData("state", "rj", null)]
    [InlineData("state", "RJ", "3304557")]
    [InlineData("municipality", null, "3304557")]
    [InlineData("municipality", "RJ", null)]
    [InlineData("municipality", "RJ", "330455")]
    [InlineData("municipality", "RJ", "330455X")]
    public void RejectsIncoherentScopes(string? scope, string? stateCode, string? municipalityCode)
    {
        var create = () => TargetRegion.Create(scope, stateCode, municipalityCode);
        create.Should().Throw<EntityValidationException>().Which.Code.Should().Be("ACCOUNTS_REGION_INVALID");
    }
}
