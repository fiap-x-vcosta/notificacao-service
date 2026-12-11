using Microsoft.Extensions.Logging;

namespace UnitTests;

public sealed record CapturedLog(
    LogLevel Level,
    string Message,
    Exception? Exception,
    IReadOnlyDictionary<string, object> Scope);

public sealed class CapturingLogger<T> : ILogger<T>
{
    private readonly List<Dictionary<string, object>> _scopes = [];

    public List<CapturedLog> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        var scope = (state as IEnumerable<KeyValuePair<string, object>>)?
            .ToDictionary(p => p.Key, p => p.Value) ?? [];
        _scopes.Add(scope);
        return new ScopeDisposable(() => _scopes.Remove(scope));
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var merged = new Dictionary<string, object>();
        foreach (var scope in _scopes)
        {
            foreach (var (key, value) in scope)
            {
                merged[key] = value;
            }
        }

        Entries.Add(new CapturedLog(logLevel, formatter(state, exception), exception, merged));
    }

    private sealed class ScopeDisposable(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}
