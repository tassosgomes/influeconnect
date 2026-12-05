using AwesomeAssertions;
using InflueConnect.SharedKernel.Observability;
using InflueConnect.SharedKernel.Results;
using Xunit;

namespace InflueConnect.UnitTests.SharedKernel;

public sealed class LogSanitizerTest
{
    [Fact(DisplayName = nameof(MaskCpfPreservesOnlyLastTwoDigits))]
    [Trait("Unit", "SharedKernel - LogSanitizer")]
    public void MaskCpfPreservesOnlyLastTwoDigits()
    {
        var masked = LogSanitizer.MaskCpf("123.456.789-34");

        masked.Should().Be("***.***.***-34");
    }

    [Fact(DisplayName = nameof(MaskCnpjPreservesOnlyLastTwoDigits))]
    [Trait("Unit", "SharedKernel - LogSanitizer")]
    public void MaskCnpjPreservesOnlyLastTwoDigits()
    {
        var masked = LogSanitizer.MaskCnpj("12.345.678/0001-34");

        masked.Should().Be("**.***.***/****-34");
    }

    [Fact(DisplayName = nameof(MaskEmailHidesLocalAndDomainParts))]
    [Trait("Unit", "SharedKernel - LogSanitizer")]
    public void MaskEmailHidesLocalAndDomainParts()
    {
        var masked = LogSanitizer.MaskEmail("tasso@example.com");

        masked.Should().Be("t***@e***.com");
    }

    [Fact(DisplayName = nameof(MaskPhonePreservesOnlyLastFourDigits))]
    [Trait("Unit", "SharedKernel - LogSanitizer")]
    public void MaskPhonePreservesOnlyLastFourDigits()
    {
        var masked = LogSanitizer.MaskPhone("(21) 98765-5678");

        masked.Should().Be("(**) ****-5678");
    }

    [Fact(DisplayName = nameof(ResultFailureExposesErrorAndDisallowsValueAccess))]
    [Trait("Unit", "SharedKernel - Result")]
    public void ResultFailureExposesErrorAndDisallowsValueAccess()
    {
        var error = Error.BusinessRule("CONNECTIONS_NO_CONTACT_RIGHT", "No contact right available.");
        var result = Result.Failure<Guid>(error);

        result.IsFailure.Should().BeTrue();
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(error);

        var act = () => _ = result.Value;
        act.Should().Throw<InvalidOperationException>();
    }
}
