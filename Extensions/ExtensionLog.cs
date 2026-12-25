using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Extensions;

/// <summary>
/// Where extensions report why they returned no result. A caller sets <see cref="Logger"/> for its own async flow
/// (every Task in <c>Services.Tasks</c> does); without one the messages are dropped.
/// </summary>
public static class ExtensionLog
{
    private static readonly AsyncLocal<ILogger?> Current = new();

    public static ILogger Logger
    {
        get => Current.Value ?? NullLogger.Instance;
        set => Current.Value = value;
    }
}
