using System.Net;

namespace Common.Tests.Helpers;

/// <summary>
/// Stands in for a remote HTTP API: answers every request with the given status code (or throws the given exception)
/// and remembers what was sent.
/// </summary>
public sealed class RecordingHttpHandler(HttpStatusCode statusCode = HttpStatusCode.OK, Exception? exception = null) : HttpMessageHandler
{
    public Uri? RequestUri { get; private set; }

    public string? RequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUri = request.RequestUri;
        RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        if (exception is not null)
            throw exception;
        return new HttpResponseMessage(statusCode);
    }
}
