using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using InflueConnect.SharedKernel.Observability;

namespace InflueConnect.EndToEndTests.Creators;

internal sealed partial class CreatorsMetricRecorder : IDisposable
{
    private static readonly HashSet<string> AllowedTagKeys = new(StringComparer.Ordinal)
    {
        "kind", "reason", "stage", "result"
    };

    private readonly MeterListener _listener = new();
    private readonly ConcurrentQueue<MetricSample> _samples = new();

    public CreatorsMetricRecorder()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == InflueConnectTelemetry.SourceName
                && instrument.Name.StartsWith("creators.", StringComparison.Ordinal))
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) =>
        {
            var recorded = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var tag in tags)
            {
                recorded[tag.Key] = tag.Value?.ToString();
            }

            _samples.Enqueue(new MetricSample(instrument.Name, measurement, recorded));
        });
        _listener.Start();
    }

    public IReadOnlyList<MetricSample> Samples(string metricName)
        => [.. _samples.Where(sample => sample.Name == metricName)];

    public void Clear()
    {
        while (_samples.TryDequeue(out _))
        {
        }
    }

    public void AssertLowCardinalityAndNoPii(params string[] forbiddenValues)
    {
        var all = _samples.ToArray();
        all.Should().NotBeEmpty();
        foreach (var sample in all)
        {
            sample.Value.Should().Be(1);
            foreach (var (key, value) in sample.Tags)
            {
                AllowedTagKeys.Should().Contain(key);
                value.Should().NotBeNullOrWhiteSpace();
                LowCardinalityValue().IsMatch(value!).Should().BeTrue(
                    $"tag '{key}' has non-low-cardinality value '{value}' on metric '{sample.Name}'");
                foreach (var forbidden in forbiddenValues.Where(item => !string.IsNullOrWhiteSpace(item)))
                {
                    value!.Should().NotContainEquivalentOf(forbidden);
                }
            }
        }
    }

    public void Dispose() => _listener.Dispose();

    [GeneratedRegex("^[a-z]+(_[a-z]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex LowCardinalityValue();

    internal sealed record MetricSample(string Name, long Value, IReadOnlyDictionary<string, string?> Tags);
}
