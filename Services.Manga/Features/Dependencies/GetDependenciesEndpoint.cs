using System.Data.Common;
using System.Text;
using Common.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using Services.Manga.Database;

namespace Services.Manga.Features.Dependencies;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class GetDependenciesEndpoint
{
    /// <summary>
    /// Returns the versions of the database and the message broker the services run on
    /// </summary>
    /// <returns>One entry per server, without a version if it could not be asked</returns>
    /// <response code="200">The versions</response>
    public static async Task<Ok<DependencyVersion[]>> Handle([FromServices] MangaContext context, [FromServices] IConnection connection,
        [FromServices] ILogger<GetDependenciesEndpoint> logger, CancellationToken ct)
    {
        DependencyVersion[] dependencies =
        [
            new("PostgreSQL", await GetDatabaseVersion(context, logger, ct)),
            new("RabbitMQ", GetBrokerVersion(connection))
        ];
        return TypedResults.Ok(dependencies);
    }

    private static async Task<string?> GetDatabaseVersion(MangaContext context, ILogger logger, CancellationToken ct)
    {
        // Not through context.Database.OpenConnectionAsync, which wraps connection errors in an InvalidOperationException.
        DbConnection database = context.Database.GetDbConnection();
        try
        {
            await database.OpenAsync(ct);
            // e.g. "18.3 (Debian 18.3-1.pgdg13+1)"
            string version = database.ServerVersion.Split(' ')[0];
            await database.CloseAsync();
            return version;
        }
        catch (DbException e)
        {
            logger.LogWarning(e, "Could not get the version of the database");
            return null;
        }
    }

    private static string? GetBrokerVersion(IConnection connection) =>
        connection.IsOpen && connection.ServerProperties?.TryGetValue("version", out object? value) is true && value is byte[] version
            ? Encoding.UTF8.GetString(version)
            : null;
}
