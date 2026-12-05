namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class OutboxMessage
{
    public const int TypeMaxLength = 200;
    public const int LastErrorMaxLength = 2000;
    public const int TraceParentMaxLength = 55;

    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredOn { get; private set; }
    public DateTime? ProcessedOn { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }
    public string? TraceParent { get; private set; }

    private OutboxMessage()
    {
    }

    public static OutboxMessage Create(
        Guid id,
        string type,
        string payload,
        DateTime occurredOn,
        string? traceParent)
        => new()
        {
            Id = id,
            Type = type,
            Payload = payload,
            OccurredOn = occurredOn,
            TraceParent = traceParent is { Length: > TraceParentMaxLength }
                ? traceParent[..TraceParentMaxLength]
                : traceParent
        };

    public void MarkProcessed(DateTime processedOn)
    {
        ProcessedOn = processedOn;
        LastError = null;
    }

    public void RecordFailure(string error)
    {
        Attempts++;
        LastError = error.Length > LastErrorMaxLength
            ? error[..LastErrorMaxLength]
            : error;
    }
}
