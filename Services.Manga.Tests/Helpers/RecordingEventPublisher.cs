using System.Text;
using Common.Services.Events;
using Moq;
using RabbitMQ.Client;

namespace Services.Manga.Tests.Helpers;

/// <summary>An <see cref="EventPublisher"/> on an open channel that records what is published.</summary>
internal sealed class RecordingEventPublisher
{
    private readonly Mock<IChannel> _channel = new();

    public RecordingEventPublisher()
    {
        _channel.Setup(c => c.IsOpen).Returns(true);
        Publisher = new EventPublisher(_channel.Object);
    }

    public EventPublisher Publisher { get; }

    /// <summary>The JSON bodies of the published events.</summary>
    public string[] Published => _channel.Invocations
        .Where(invocation => invocation.Method.Name == nameof(IChannel.BasicPublishAsync))
        .Select(invocation => Encoding.UTF8.GetString(invocation.Arguments.OfType<ReadOnlyMemory<byte>>().Single().Span))
        .ToArray();
}
