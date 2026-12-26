using System.Net;
using Common.Services;
using Common.Tests;
using Common.Tests.Helpers;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Notifications.Features.Dependencies;

namespace Services.Notifications.Tests.Features.Dependencies;

public sealed class GetDependenciesEndpointTests : TrangaTest
{
    private async Task<DependencyVersion[]> Get(RecordingHttpHandler handler)
    {
        Ok<DependencyVersion[]> result = await GetDependenciesEndpoint.Get(NullLogger.Instance, ct, new HttpClient(handler));
        return result.Value!;
    }

    [Fact]
    public async Task Get_ReturnsTheAppriseVersion()
    {
        RecordingHttpHandler handler = new(responseBody: """{"version":"1.9.5","schemas":[]}""");

        DependencyVersion[] dependencies = await Get(handler);

        Assert.Equal([new DependencyVersion("Apprise", "1.9.5")], dependencies);
        Assert.EndsWith("/details/", handler.RequestUri!.AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "<html></html>")]
    [InlineData(HttpStatusCode.Forbidden, "")]
    public async Task Get_AppriseFails_ReturnsNoVersion(HttpStatusCode statusCode, string body)
    {
        DependencyVersion[] dependencies = await Get(new RecordingHttpHandler(statusCode, responseBody: body));

        Assert.Equal([new DependencyVersion("Apprise", null)], dependencies);
    }
}
