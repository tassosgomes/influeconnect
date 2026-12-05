namespace InflueConnect.SharedKernel.Exceptions;

public sealed class NotFoundException(string code, string message) : UseCaseException(code, message)
{
    public NotFoundException(string message)
        : this("RESOURCE_NOT_FOUND", message)
    {
    }

    public static void ThrowIfNull(object? value, string message, string code = "RESOURCE_NOT_FOUND")
    {
        if (value is null)
        {
            throw new NotFoundException(code, message);
        }
    }
}
