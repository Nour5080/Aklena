using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Keeps every line the API logs, so a test can read them. Add it as an ILoggerProvider.</summary>
public sealed class TestLog : ILoggerProvider
{
    public record Line(string Category, LogLevel Level, string Text);

    private readonly ConcurrentQueue<Line> _lines = new();

    public IReadOnlyList<Line> Lines => [.. _lines];

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _lines);

    public void Dispose() { }

    private class Logger(string category, ConcurrentQueue<Line> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue(new Line(category, logLevel, formatter(state, exception)));
    }
}
