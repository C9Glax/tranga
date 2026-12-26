using System.Net.Http.Json;
using Common.Settings;
using Extensions.Data;

namespace Extensions.Extensions.AppriseExtensions;

/// <summary>
/// Sends notifications to the service addressed by an Apprise URL, through the stateless <c>/notify</c> endpoint of an
/// <see href="https://github.com/caronc/apprise-api">apprise-api</see> instance (<c>APPRISE_URL</c>).
/// </summary>
public class AppriseExtension(string serviceUrl, HttpClient? client = null) : INotificationExtension
{
    // Deliberately without retries: repeating a request that partly succeeded would send the message twice.
    internal static readonly HttpClient DefaultClient = new();

    public string ServiceUrl { get; init; } = serviceUrl;

    /// <inheritdoc />
    /// <exception cref="HttpRequestException">Apprise is unreachable, rejected the URL, or could not deliver.</exception>
    public async Task SendNotification(Notification notification, CancellationToken ct)
    {
        bool markdown = !string.IsNullOrWhiteSpace(notification.Markdown);
        string? content = markdown ? notification.Markdown : notification.Text;
        // Apprise rejects an empty body (chapter titles can be empty), the title takes its place then.
        bool titleOnly = string.IsNullOrWhiteSpace(content);

        NotifyRequest request = new(
            Urls: ServiceUrl,
            Title: titleOnly ? string.Empty : notification.Title,
            Body: titleOnly ? notification.Title : content!,
            Type: notification.Level switch
            {
                Level.Success => "success",
                Level.Warning => "warning",
                Level.Error => "failure",
                _ => "info"
            },
            Format: markdown ? "markdown" : "text");

        using HttpResponseMessage response = await (client ?? DefaultClient)
            .PostAsJsonAsync($"{EnvVars.AppriseUrl.TrimEnd('/')}/notify", request, ct);
        response.EnsureSuccessStatusCode();
    }

    private sealed record NotifyRequest(string Urls, string Title, string Body, string Type, string Format);
}
