using System.Diagnostics;
using System.Text.Json;
using FluentValidation;
using InflueConnect.SharedKernel.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InflueConnect.Api.ExceptionHandlers;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        var problemDetails = exception switch
        {
            BadHttpRequestException invalidRequest => CreateBodyProblem(invalidRequest, httpContext, traceId),
            ValidationException validationEx => CreateValidationProblem(validationEx, httpContext, traceId),
            NotFoundException notFoundEx => CreateProblem(
                StatusCodes.Status404NotFound,
                "/problems/not-found",
                "Resource not found",
                notFoundEx.Message,
                notFoundEx.Code,
                httpContext,
                traceId),
            EntityValidationException domainEx => CreateProblem(
                StatusCodes.Status422UnprocessableEntity,
                "/problems/business-rule-violation",
                "Business rule violation",
                domainEx.Message,
                domainEx.Code,
                httpContext,
                traceId),
            RelatedAggregateException relatedEx => CreateProblem(
                StatusCodes.Status422UnprocessableEntity,
                "/problems/related-aggregate-not-found",
                "Related resource not found",
                relatedEx.Message,
                relatedEx.Code,
                httpContext,
                traceId),
            _ => CreateUnexpectedProblem(httpContext, traceId)
        };

        LogException(exception, problemDetails.Status ?? StatusCodes.Status500InternalServerError, traceId);

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }

    private void LogException(Exception exception, int statusCode, string traceId)
    {
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError("Unhandled {ExceptionType} while processing request (TraceId: {TraceId})",
                exception.GetType().Name, traceId);
            return;
        }

        logger.LogInformation(
            "Request rejected with status {StatusCode} ({ExceptionType}, TraceId: {TraceId})",
            statusCode,
            exception.GetType().Name,
            traceId);
    }

    private static ProblemDetails CreateValidationProblem(
        ValidationException exception,
        HttpContext httpContext,
        string traceId)
    {
        var errors = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        var problem = CreateProblem(
            StatusCodes.Status400BadRequest,
            "/problems/validation-error",
            "Validation error",
            "One or more validation errors occurred.",
            "VALIDATION_ERROR",
            httpContext,
            traceId);

        problem.Extensions["errors"] = errors;
        return problem;
    }

    private static ProblemDetails CreateBodyProblem(
        BadHttpRequestException exception,
        HttpContext httpContext,
        string traceId)
    {
        var problem = CreateProblem(
            StatusCodes.Status400BadRequest,
            "/problems/validation-error",
            "Validation error",
            "The request body is invalid.",
            "VALIDATION_ERROR",
            httpContext,
            traceId);

        var field = (exception.InnerException as JsonException)?.Path?.ToLowerInvariant() switch
        {
            "$.role" => "role",
            "$.name" => "name",
            "$.email" => "email",
            "$.password" => "password",
            "$.isadult" => "isAdult",
            "$.acceptedtermsversion" => "acceptedTermsVersion",
            "$.token" => "token",
            "$.refreshtoken" => "refreshToken",
            _ => "body"
        };
        problem.Extensions["errors"] = new Dictionary<string, string[]>
        {
            [field] = ["Provide a valid value."]
        };

        return problem;
    }

    private static ProblemDetails CreateUnexpectedProblem(HttpContext httpContext, string traceId)
        => CreateProblem(
            StatusCodes.Status500InternalServerError,
            "/problems/unexpected-error",
            "Unexpected error",
            "An unexpected error occurred while processing the request.",
            "INTERNAL_ERROR",
            httpContext,
            traceId);

    private static ProblemDetails CreateProblem(
        int status,
        string type,
        string title,
        string detail,
        string code,
        HttpContext httpContext,
        string traceId)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Type = type,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["code"] = ErrorCodeMetadata.For(httpContext, code);
        problem.Extensions["traceId"] = traceId;
        return problem;
    }
}
