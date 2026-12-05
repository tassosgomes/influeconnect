namespace InflueConnect.SharedKernel.Exceptions;

public sealed class RelatedAggregateException(
    string code,
    string message,
    IReadOnlyCollection<Guid> missingIds) : UseCaseException(code, message)
{
    public IReadOnlyCollection<Guid> MissingIds { get; } = missingIds;
}
