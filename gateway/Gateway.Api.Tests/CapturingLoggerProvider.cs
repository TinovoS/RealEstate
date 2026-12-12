using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Gateway.Api.Tests;

// Test-only logger provider that records which logging scopes were active for each log entry.
internal sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider? _scopeProvider;

    // One item per log entry; thread-safe because requests log from many threads.
    public ConcurrentQueue<IReadOnlyList<object?>> EntryScopes { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    public void Dispose()
    {
    }

    public bool HasScopeValue(string key, string value) =>
        EntryScopes.Any(scopes => scopes.OfType<IEnumerable<KeyValuePair<string, object>>>()
            .Any(scope => scope.Any(pair => pair.Key == key && Equals(pair.Value, value))));

    private sealed class CapturingLogger(CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
            provider._scopeProvider?.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var scopes = new List<object?>();
            provider._scopeProvider?.ForEachScope((scope, list) => list.Add(scope), scopes);
            provider.EntryScopes.Enqueue(scopes);
        }
    }
}
