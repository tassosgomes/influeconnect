using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace InflueConnect.EndToEndTests.Creators;

internal sealed class ProfileTelemetryRecorder
{
    public ConcurrentQueue<string> Logs { get; } = new();
    public ConcurrentQueue<Activity> Spans { get; } = new();

    public ILoggerProvider LoggerProvider => new ProfileLoggerProvider(this);
    public BaseProcessor<Activity> TraceProcessor => new ProfileTraceProcessor(this);
    public bool Enabled { get; set; }

    private sealed class ProfileTraceProcessor(ProfileTelemetryRecorder owner) : BaseProcessor<Activity>
    {
        public override void OnEnd(Activity data)
        {
            if (owner.Enabled)
            {
                owner.Spans.Enqueue(data);
            }
        }
    }

    private sealed class ProfileLoggerProvider(ProfileTelemetryRecorder owner) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => owner.Enabled;
        public void Dispose() { }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                owner.Logs.Enqueue($"{formatter(state, exception)} {exception}");
            }
        }
    }
}
