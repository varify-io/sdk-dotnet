using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Varify.Tests.Support;

internal sealed class CollectingLogger : ILogger
{
    private readonly ConcurrentQueue<string> _events = new();

    /// <summary>The names of the logged events, such as <c>Timeout</c>.</summary>
    public IReadOnlyCollection<string> Events => _events;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) => _events.Enqueue(eventId.Name ?? "");
}
