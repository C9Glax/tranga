using System.Net;
using Extensions.Helpers;
using Microsoft.Extensions.Logging;

namespace Extensions.Tests.Helpers;

public class ImageDownloaderTests
{
    [Fact]
    public async Task DownloadAsync_WhenAllAttemptsFail_LogsUrlAndReason()
    {
        RecordingLogger logger = new();
        ExtensionLog.Logger = logger;
        using HttpClient client = new(new NotFoundHandler());

        Assert.Null(await ImageDownloader.DownloadAsync(client,
            () => new HttpRequestMessage(HttpMethod.Get, "https://example.invalid/1.jpg"), null,
            TestContext.Current.CancellationToken, attempts: 1));

        string message = Assert.Single(logger.Messages);
        Assert.Contains("https://example.invalid/1.jpg", message);
        Assert.Contains("HTTP 404", message);
    }

    private sealed class NotFoundHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private sealed class RecordingLogger : ILogger
    {
        internal readonly List<string> Messages = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
