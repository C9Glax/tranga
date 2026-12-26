using System.Text.Json;
using Common.Services;
using Extensions.Extensions.AppriseExtensions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Services.Notifications.Features.Dependencies;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class GetDependenciesEndpoint
{
    /// <summary>
    /// Returns the version of the Apprise instance notifications are sent with
    /// </summary>
    /// <returns>The Apprise entry, without a version if apprise-api could not be reached</returns>
    /// <response code="200">The version</response>
    public static Task<Ok<DependencyVersion[]>> Handle(ILogger<GetDependenciesEndpoint> logger, CancellationToken ct) =>
        Get(logger, ct);

    internal static async Task<Ok<DependencyVersion[]>> Get(ILogger logger, CancellationToken ct, HttpClient? client = null)
    {
        string? version = null;
        try
        {
            version = await AppriseCatalog.GetVersion(ct, client);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "Could not get the version of Apprise from apprise-api");
        }

        DependencyVersion[] dependencies = [new("Apprise", version)];
        return TypedResults.Ok(dependencies);
    }
}
