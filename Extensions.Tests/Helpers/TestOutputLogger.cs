using Microsoft.Extensions.Logging;

namespace Extensions.Tests.Helpers;

/// <summary>
/// Writes what an extension logs into the output of the running test, so that a failed test against a real website
/// says what the website answered. Set it with <c>ExtensionLog.Logger = new TestOutputLogger()</c>.
/// </summary>
internal sealed class TestOutputLogger : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        TestContext.Current.TestOutputHelper?.WriteLine($"{logLevel}: {formatter(state, exception)} {exception?.Message}");
}
