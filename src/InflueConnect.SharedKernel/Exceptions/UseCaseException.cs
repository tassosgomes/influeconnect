namespace InflueConnect.SharedKernel.Exceptions;

public abstract class UseCaseException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
