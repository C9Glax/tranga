using System.Net;
using System.Text.Json;
using Common.Tests;
using Common.Tests.Helpers;
using Extensions.Data;
using Extensions.Extensions.AppriseExtensions;

namespace Extensions.Tests.Extensions;

public sealed class AppriseExtensionTests : TrangaTest
{
    private async Task<JsonElement> Send(Notification notification)
    {
        RecordingHttpHandler handler = new();
        using HttpClient client = new(handler);

        await new AppriseExtension("ntfy://host/topic", client).SendNotification(notification, ct);

        Assert.Equal("/notify", handler.RequestUri!.AbsolutePath);
        return JsonDocument.Parse(handler.RequestBody!).RootElement;
    }

    [Fact]
    public async Task SendNotification_PostsUrlAndContent()
    {
        JsonElement request = await Send(new Notification("Title", Text: "Text"));

        Assert.Equal("ntfy://host/topic", request.GetProperty("urls").GetString());
        Assert.Equal("Title", request.GetProperty("title").GetString());
        Assert.Equal("Text", request.GetProperty("body").GetString());
        Assert.Equal("text", request.GetProperty("format").GetString());
    }

    [Fact]
    public async Task SendNotification_PrefersMarkdown()
    {
        JsonElement request = await Send(new Notification("Title", Text: "Text", Markdown: "**Text**"));

        Assert.Equal("**Text**", request.GetProperty("body").GetString());
        Assert.Equal("markdown", request.GetProperty("format").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task SendNotification_WithoutText_SendsTitleAsBody(string? text)
    {
        JsonElement request = await Send(new Notification("Title", Text: text));

        Assert.Equal("Title", request.GetProperty("body").GetString());
        Assert.Equal(string.Empty, request.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(Level.Info, "info")]
    [InlineData(Level.Success, "success")]
    [InlineData(Level.Warning, "warning")]
    [InlineData(Level.Error, "failure")]
    public async Task SendNotification_MapsLevelToType(Level level, string type)
    {
        JsonElement request = await Send(new Notification("Title", level, "Text"));

        Assert.Equal(type, request.GetProperty("type").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.FailedDependency)]
    public async Task SendNotification_RejectedByApprise_Throws(HttpStatusCode statusCode)
    {
        using HttpClient client = new(new RecordingHttpHandler(statusCode));
        AppriseExtension extension = new("ntfy://host/topic", client);

        await Assert.ThrowsAsync<HttpRequestException>(() => extension.SendNotification(new Notification("Title"), ct));
    }

    [Fact]
    public void CreateServiceUrl_UsesAppriseSyntax()
    {
        Assert.Equal("tgram://123:abc/-100", Telegram.CreateServiceUrl("123:abc", "-100"));
        Assert.Equal("discord://id/token?botname=Tranga", Discord.CreateServiceUrl("id", "token"));
        Assert.Equal("gotifys://host:443/token", Gotify.CreateServiceUrl(true, "host", 443, "token"));
        Assert.Equal("ntfy://host:80/topic", NtfySh.CreateServiceUrl(false, "host", 80, "topic"));
    }

    [Fact]
    public void CreateServiceUrl_Ntfy_EncodesCredentials()
    {
        Assert.Equal("ntfys://us%40er:p%3Aa%2Fss%23@host:443/topic",
            NtfySh.CreateServiceUrl(true, "host", 443, "topic", "us@er", "p:a/ss#"));
    }
}
