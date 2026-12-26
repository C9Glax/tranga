using Common.Services;
using Common.Tests;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RabbitMQ.Client;
using Services.Manga.Database;
using Services.Manga.Features.Dependencies;
using Services.Manga.Tests.Helpers;

namespace Services.Manga.Tests.Features.Dependencies;

public class GetDependenciesEndpointTests : TrangaTest
{
    private static IConnection Broker(bool isOpen)
    {
        Mock<IConnection> connection = new();
        connection.SetupGet(c => c.IsOpen).Returns(isOpen);
        connection.SetupGet(c => c.ServerProperties).Returns(new Dictionary<string, object?> { ["version"] = "4.3.1"u8.ToArray() });
        return connection.Object;
    }

    private async Task<DependencyVersion[]> Get(MangaContext context, IConnection broker)
    {
        Ok<DependencyVersion[]> result =
            await GetDependenciesEndpoint.Handle(context, broker, NullLogger<GetDependenciesEndpoint>.Instance, ct);
        return result.Value!;
    }

    [Fact]
    public async Task GetDependencies_ReturnsTheVersionsTheServersReport()
    {
        await using MangaContext context = MangaContextFactory.Create();

        DependencyVersion[] dependencies = await Get(context, Broker(isOpen: true));

        Assert.Equal(["PostgreSQL", "RabbitMQ"], dependencies.Select(d => d.Name));
        Assert.Matches(@"^\d+(\.\d+)+$", dependencies[0].Version); // the test database is SQLite
        Assert.Equal("4.3.1", dependencies[1].Version);
    }

    [Fact]
    public async Task GetDependencies_ServersUnreachable_ReturnsNoVersions()
    {
        DbContextOptions<MangaContext> options = new DbContextOptionsBuilder<MangaContext>()
            .UseSqlite($"Data Source={Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.db")}")
            .Options;
        await using MangaContext context = new(options);

        DependencyVersion[] dependencies = await Get(context, Broker(isOpen: false));

        Assert.All(dependencies, d => Assert.Null(d.Version));
    }
}
