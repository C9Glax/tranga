using System.Net;
using System.Text.Json;
using Common.Tests;
using Common.Tests.Helpers;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Notifications.Database;
using Services.Notifications.Entities;
using Services.Notifications.Features.Extensions.PutExtensions;
using Services.Notifications.Tests.Helpers;

namespace Services.Notifications.Tests.Features.Extensions.PutExtensions;

public sealed class PutExtensionAppriseEndpointTests : TrangaTest
{
    private static PutExtensionAppriseEndpoint.PutExtensionRequestAppriseServiceUrl Request(string serviceUrl) =>
        new("MyExtension", serviceUrl);

    [Fact]
    public void Request_DeserializesFromApiBody()
    {
        PutExtensionAppriseEndpoint.PutExtensionRequestAppriseServiceUrl? request =
            JsonSerializer.Deserialize<PutExtensionAppriseEndpoint.PutExtensionRequestAppriseServiceUrl>(
                """{"name":"MyExtension","serviceUrl":"ntfy://host/topic"}""", JsonSerializerOptions.Web);

        Assert.Equal(Request("ntfy://host/topic"), request);
    }

    private Task<Results<Ok<NotificationExtension>, BadRequest>> Add(
        NotificationsContext context, PutExtensionAppriseEndpoint.PutExtensionRequestApprise request, RecordingHttpHandler handler) =>
        PutExtensionAppriseEndpoint.Add(context, request, NullLogger.Instance, ct, new HttpClient(handler));

    [Fact]
    public async Task Add_TestNotificationDelivered_StoresExtension()
    {
        await using NotificationsContext context = NotificationsContextFactory.Create();
        RecordingHttpHandler handler = new();

        Results<Ok<NotificationExtension>, BadRequest> result = await Add(context, Request("ntfy://host/topic"), handler);

        Guid id = Assert.IsType<Ok<NotificationExtension>>(result.Result).Value!.Id;
        DbAppriseExtension stored = Assert.IsType<DbAppriseExtension>(await context.NotificationExtensions.SingleAsync(ct));
        Assert.Equal(id, stored.Id);
        Assert.Equal("ntfy://host/topic", stored.ServiceUrl);
        Assert.NotNull(handler.RequestBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.FailedDependency)]
    public async Task Add_TestNotificationRejected_StoresNothing(HttpStatusCode statusCode)
    {
        await using NotificationsContext context = NotificationsContextFactory.Create();

        Results<Ok<NotificationExtension>, BadRequest> result =
            await Add(context, Request("ntfy://host/topic"), new RecordingHttpHandler(statusCode));

        Assert.IsType<BadRequest>(result.Result);
        Assert.Empty(await context.NotificationExtensions.ToListAsync(ct));
    }

    [Fact]
    public async Task Add_AppriseUnreachableOrTimingOut_StoresNothing()
    {
        await using NotificationsContext context = NotificationsContextFactory.Create();

        foreach (Exception exception in new Exception[] { new HttpRequestException(), new TaskCanceledException() })
        {
            Results<Ok<NotificationExtension>, BadRequest> result =
                await Add(context, Request("ntfy://host/topic"), new RecordingHttpHandler(exception: exception));

            Assert.IsType<BadRequest>(result.Result);
        }

        Assert.Empty(await context.NotificationExtensions.ToListAsync(ct));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Add_EmptyServiceUrl_IsRejectedWithoutSending(string serviceUrl)
    {
        await using NotificationsContext context = NotificationsContextFactory.Create();
        RecordingHttpHandler handler = new();

        Results<Ok<NotificationExtension>, BadRequest> result = await Add(context, Request(serviceUrl), handler);

        Assert.IsType<BadRequest>(result.Result);
        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task Add_Telegram_StoresAppriseUrl()
    {
        await using NotificationsContext context = NotificationsContextFactory.Create();
        PutExtensionTelegramEndpoint.PutExtensionRequestTelegram request = new("MyExtension", "123:abc", "-100");

        await Add(context, request, new RecordingHttpHandler());

        DbAppriseExtension stored = Assert.IsType<DbAppriseExtension>(await context.NotificationExtensions.SingleAsync(ct));
        Assert.Equal("tgram://123:abc/-100", stored.ServiceUrl);
    }
}
