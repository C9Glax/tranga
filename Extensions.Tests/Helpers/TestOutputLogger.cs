using Microsoft.Extensions.Logging;

namespace Extensions.Tests.Helpers;

/// <summary>
/// Writes what an extension logs into the output of the running test, so that a failed test against a real website
/// says what the website answered. Set it with <c>ExtensionLog.Logger = new TestOutputLogger()</c>.
/// </summary>
internal sealed class TestOutputLogger : ILogger
{
    /// <summary>
    /// Whether a page or image was given up on because the website answered with a server error (5xx). That is a
    /// failure of the website, which says nothing about the code under test.
    /// </summary>
    public bool SawServerError { get; private set; }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        // "Status" is what a page request logs, "Reason" what an image download logs.
        if (state is IEnumerable<KeyValuePair<string, object?>> values && values.Any(value =>
                value is { Key: "Status", Value: int and >= 500 } ||
                value is { Key: "Reason", Value: string reason } && reason.StartsWith("HTTP 5")))
            SawServerError = true;

        TestContext.Current.TestOutputHelper?.WriteLine($"{logLevel}: {formatter(state, exception)} {exception?.Message}");
    }
}
