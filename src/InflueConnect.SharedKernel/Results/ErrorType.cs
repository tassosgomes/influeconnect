namespace InflueConnect.SharedKernel.Results;

public enum ErrorType
{
    Validation = 0,
    NotFound = 1,
    BusinessRule = 2,
    Conflict = 3,
    Forbidden = 4,
    Unauthorized = 5,
    Unexpected = 6,
    TooManyRequests = 7
}
