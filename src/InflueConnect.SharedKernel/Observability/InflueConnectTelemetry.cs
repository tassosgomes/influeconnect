using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace InflueConnect.SharedKernel.Observability;

public static class InflueConnectTelemetry
{
    public const string SourceName = "InflueConnect";

    public static readonly ActivitySource ActivitySource = new(SourceName);
    public static readonly Meter Meter = new(SourceName);
}
