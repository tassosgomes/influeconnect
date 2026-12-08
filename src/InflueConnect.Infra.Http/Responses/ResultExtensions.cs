using System.Diagnostics;
using System.Globalization;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Http;

namespace InflueConnect.Infra.Http.Responses;

public static class ResultExtensions
{
    public static IResult ToProblemResult(this Result result, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(httpContext);

        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to a ProblemDetails response.");
        }

        var error = result.Error;
        var (status, type, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "/problems/validation-error", "Validation error"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "/problems/not-found", "Resource not found"),
            ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "/problems/business-rule-violation", "Business rule violation"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "/problems/conflict", "Conflict"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "/problems/forbidden", "Forbidden"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "/problems/unauthorized", "Unauthorized"),
            ErrorType.TooManyRequests => (StatusCodes.Status429TooManyRequests, "/problems/too-many-requests", "Too many requests"),
            _ => (StatusCodes.Status500InternalServerError, "/problems/unexpected-error", "Unexpected error")
        };

        if (error.RetryAfter is { } retryAfter)
        {
            httpContext.Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds))
                .ToString(CultureInfo.InvariantCulture);
        }

        var detail = status >= StatusCodes.Status500InternalServerError
            ? "An unexpected error occurred while processing the request."
            : error.Message;

        var extensions = new Dictionary<string, object?>
        {
            ["code"] = error.Code,
            ["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier
        };

        if (error.Errors is not null)
        {
            extensions["errors"] = error.Errors;
        }

        if (error.Missing is not null)
        {
            extensions["missing"] = error.Missing;
        }

        return TypedResults.Problem(
            detail: detail,
            instance: httpContext.Request.Path,
            statusCode: status,
            title: title,
            type: type,
            extensions: extensions);
    }
}
