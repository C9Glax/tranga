using System.Net;

namespace Common.Tests.Helpers;

/// <summary>
/// Stands in for a remote HTTP API: answers every request with the given status code and body (or throws the given
/// exception) and remembers what was sent.
/// </summary>
public sealed class RecordingHttpHandler(HttpStatusCode statusCode = HttpStatusCode.OK, Exception? exception = null, string responseBody = "") : HttpMessageHandler
{
    public Uri? RequestUri { get; private set; }

    public string? RequestBody { get; private set; }

    public string? Accept { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestUri = request.RequestUri;
        RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Accept = request.Headers.Accept.ToString();
        if (exception is not null)
            throw exception;
        return new HttpResponseMessage(statusCode) { Content = new StringContent(responseBody) };
    }
}
