namespace InflueConnect.SharedKernel.Results;

public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Unexpected);

    public static Error Validation(string code, string message)
        => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message)
        => new(code, message, ErrorType.NotFound);

    public static Error BusinessRule(string code, string message)
        => new(code, message, ErrorType.BusinessRule);

    public static Error Conflict(string code, string message)
        => new(code, message, ErrorType.Conflict);

    public static Error Forbidden(string code, string message)
        => new(code, message, ErrorType.Forbidden);

    public static Error Unauthorized(string code, string message)
        => new(code, message, ErrorType.Unauthorized);

    public TimeSpan? RetryAfter { get; private init; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }
    public IReadOnlyList<string>? Missing { get; init; }

    public static Error TooManyRequests(string code, string message, TimeSpan retryAfter)
        => new(code, message, ErrorType.TooManyRequests) { RetryAfter = retryAfter };

    public static Error Unexpected(string code, string message)
        => new(code, message, ErrorType.Unexpected);
}
