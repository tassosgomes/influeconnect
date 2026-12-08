using AwesomeAssertions;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace InflueConnect.IntegrationTests.Http;

public sealed class ResultExtensionsTest
{
    [Fact(DisplayName = nameof(IncludesOptionalProblemExtensionsWhenProvided))]
    [Trait("Integration", "Http - ProblemDetails")]
    public void IncludesOptionalProblemExtensionsWhenProvided()
    {
        var errors = new Dictionary<string, string[]> { ["photo"] = ["Add a photo."] };
        var error = Error.BusinessRule("CREATORS_SHOWCASE_INCOMPLETE", "Complete your showcase.") with
        {
            Errors = errors,
            Missing = ["photo", "activePackage"]
        };

        var result = Result.Failure(error).ToProblemResult(new DefaultHttpContext());
        var problem = result.Should().BeOfType<ProblemHttpResult>().Which.ProblemDetails;
        problem.Extensions["errors"].Should().BeEquivalentTo(errors);
        problem.Extensions["missing"].Should().BeEquivalentTo(new[] { "photo", "activePackage" });
        problem.Extensions["code"].Should().Be("CREATORS_SHOWCASE_INCOMPLETE");
    }

    [Fact(DisplayName = nameof(LeavesAbsentExtensionsOutAndPreservesRetryAfter))]
    [Trait("Integration", "Http - ProblemDetails")]
    public void LeavesAbsentExtensionsOutAndPreservesRetryAfter()
    {
        var context = new DefaultHttpContext();
        var error = Error.TooManyRequests("ACCOUNTS_TOO_MANY_REQUESTS", "Try later.", TimeSpan.FromSeconds(2.2));

        var result = Result.Failure(error).ToProblemResult(context);
        var problem = result.Should().BeOfType<ProblemHttpResult>().Which.ProblemDetails;
        problem.Extensions.Keys.Should().BeEquivalentTo("code", "traceId");
        context.Response.Headers.RetryAfter.ToString().Should().Be("3");
    }
}
