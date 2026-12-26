using System.Net;
using System.Text.Json;
using Common.Tests;
using Common.Tests.Helpers;
using Extensions.Extensions.AppriseExtensions;

namespace Extensions.Tests.Extensions;

public sealed class AppriseCatalogTests : TrangaTest
{
    // shaped like the answer of apprise-api's /details/, reduced to what is read from it
    private const string Details =
        """
        {"version":"2.4.0","schemas":[
          {"service_name":"Zulip","setup_url":null,"protocols":["zulip"],"secure_protocols":null,
           "details":{"templates":["{schema}://{token}"],"tokens":{
             "token":{"name":"Token","type":"string","private":true},
             "schema":{"name":"Schema","type":"choice:string","private":false,"values":["zulip"]}}}},
          {"service_name":"ntfy","setup_url":"https://appriseit.com/services/ntfy/","protocols":["ntfy"],"secure_protocols":["ntfys"],
           "details":{"templates":["{schema}://{host}","{schema}://{user}:{password}@{host}/{targets}"],"tokens":{
             "host":{"name":"Hostname","type":"string","private":false},
             "user":{"name":"Username","type":"string","private":false},
             "password":{"name":"Password","type":"string","private":true},
             "target_topic":{"name":"Topic","type":"string","private":false},
             "target_user":{"name":"User","type":"string","private":false,"prefix":"@"},
             "targets":{"name":"Targets","type":"list:string","private":false,"delim":["/"],"group":["target_topic","target_user"]},
             "schema":{"name":"Schema","type":"choice:string","private":false,"values":["ntfy","ntfys"]}}}}
        ]}
        """;

    private async Task<AppriseService[]> GetServices(RecordingHttpHandler handler)
    {
        using HttpClient client = new(handler);
        return await AppriseCatalog.GetServices(ct, client);
    }

    [Fact]
    public async Task GetServices_AsksForJson()
    {
        RecordingHttpHandler handler = new(responseBody: Details);

        await GetServices(handler);

        Assert.Equal("/details/", handler.RequestUri!.AbsolutePath);
        Assert.Equal("application/json", handler.Accept);
    }

    [Fact]
    public async Task GetServices_ReadsServicesSortedByName()
    {
        AppriseService[] services = await GetServices(new RecordingHttpHandler(responseBody: Details));

        Assert.Equal(["ntfy", "Zulip"], services.Select(s => s.Name));
        Assert.Equal("https://appriseit.com/services/ntfy/", services[0].SetupUrl);
        Assert.Equal(["ntfys", "ntfy"], services[0].Schemas);
        Assert.Equal(2, services[0].Templates.Length);
    }

    [Fact]
    public async Task GetServices_ReturnsTheFieldsOfTheTemplatesInUrlOrder()
    {
        AppriseServiceField[] fields = (await GetServices(new RecordingHttpHandler(responseBody: Details)))[0].Fields;

        Assert.Equal(["user", "password", "host", "targets"], fields.Select(f => f.Key));
        Assert.True(fields[1].Secret);
        Assert.False(fields[0].Secret);
        Assert.Null(fields[0].ListDelimiter);
        Assert.Equal("/", fields[3].ListDelimiter);
        Assert.Equal("Topic, @User", fields[3].Hint);
    }

    [Fact]
    public async Task GetServices_NotSuccessful_Throws()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => GetServices(new RecordingHttpHandler(HttpStatusCode.Forbidden)));
    }

    [Fact]
    public async Task GetServices_NotJson_Throws()
    {
        await Assert.ThrowsAsync<JsonException>(() => GetServices(new RecordingHttpHandler(responseBody: "<html></html>")));
    }
}
