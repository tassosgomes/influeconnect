using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace InflueConnect.IntegrationTests.Worker;

/// <summary>
/// Records the exceptions logged by the host. The host logs a startup failure before it disposes itself,
/// so reading it here does not race with that disposal, unlike the exception seen by the test client.
/// </summary>
internal sealed class StartupFailureRecorder : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<Exception> _failures = new();

    public IReadOnlyCollection<Exception> Failures => _failures;

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (exception is not null && IsEnabled(logLevel))
        {
            _failures.Enqueue(exception);
        }
    }

    public void Dispose()
    {
    }
}
