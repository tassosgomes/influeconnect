using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

internal static class ShowcaseErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "CREATORS_SHOWCASE_NOT_FOUND", "This account has not started a showcase.");
}
