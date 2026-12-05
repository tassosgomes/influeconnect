namespace InflueConnect.SharedKernel.Exceptions;

public sealed class EntityValidationException(string code, string message) : DomainException(code, message)
{
    public EntityValidationException(string message)
        : this("DOMAIN_VALIDATION_ERROR", message)
    {
    }
}
