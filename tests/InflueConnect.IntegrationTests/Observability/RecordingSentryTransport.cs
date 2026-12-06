using System.Text.Json;
using Sentry.Extensibility;
using Sentry.Protocol.Envelopes;

namespace InflueConnect.IntegrationTests.Observability;

internal sealed class RecordingSentryTransport(string itemType) : ITransport
{
    private readonly TaskCompletionSource<JsonElement> _payload = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<JsonElement> WaitForPayloadAsync(CancellationToken cancellationToken) =>
        _payload.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

    public async Task SendEnvelopeAsync(Envelope envelope, CancellationToken cancellationToken)
    {
        foreach (var item in envelope.Items.Where(item => item.TryGetType() == itemType))
        {
            using var stream = new MemoryStream();
            await item.Payload.SerializeAsync(stream, null, cancellationToken);
            stream.Position = 0;
            _payload.TrySetResult(await JsonSerializer.DeserializeAsync<JsonElement>(stream, cancellationToken: cancellationToken));
        }
    }
}
