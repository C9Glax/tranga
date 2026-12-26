using System.Net;
using Common.Tests;
using Common.Tests.Helpers;
using Extensions.Extensions.AppriseExtensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Notifications.Features.Extensions;

namespace Services.Notifications.Tests.Features.Extensions;

public sealed class GetAppriseServicesEndpointTests : TrangaTest
{
    private Task<Results<Ok<AppriseService[]>, StatusCodeHttpResult>> Get(RecordingHttpHandler handler) =>
        GetAppriseServicesEndpoint.Get(NullLogger.Instance, ct, new HttpClient(handler));

    [Fact]
    public async Task Get_ReturnsServices()
    {
        Results<Ok<AppriseService[]>, StatusCodeHttpResult> result =
            await Get(new RecordingHttpHandler(responseBody: """{"schemas":[]}"""));

        Assert.Empty(Assert.IsType<Ok<AppriseService[]>>(result.Result).Value!);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "<html></html>")]
    [InlineData(HttpStatusCode.Forbidden, "")]
    public async Task Get_AppriseFails_ReturnsBadGateway(HttpStatusCode statusCode, string body)
    {
        Results<Ok<AppriseService[]>, StatusCodeHttpResult> result = await Get(new RecordingHttpHandler(statusCode, responseBody: body));

        Assert.Equal(502, Assert.IsType<StatusCodeHttpResult>(result.Result).StatusCode);
    }
}
