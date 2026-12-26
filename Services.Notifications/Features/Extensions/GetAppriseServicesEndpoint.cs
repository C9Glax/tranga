using System.Text.Json;
using Extensions.Extensions.AppriseExtensions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Services.Notifications.Features.Extensions;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class GetAppriseServicesEndpoint
{
    /// <summary>
    /// Returns the services Apprise can send to, and the fields their URLs are made of
    /// </summary>
    /// <returns>All services supported by the configured apprise-api instance</returns>
    /// <response code="200">The supported services</response>
    /// <response code="502">apprise-api could not be reached</response>
    public static Task<Results<Ok<AppriseService[]>, StatusCodeHttpResult>> Handle(ILogger<GetAppriseServicesEndpoint> logger, CancellationToken ct) =>
        Get(logger, ct);

    internal static async Task<Results<Ok<AppriseService[]>, StatusCodeHttpResult>> Get(ILogger logger, CancellationToken ct, HttpClient? client = null)
    {
        try
        {
            return TypedResults.Ok(await AppriseCatalog.GetServices(ct, client));
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "Could not get the supported services from apprise-api");
            return TypedResults.StatusCode(StatusCodes.Status502BadGateway);
        }
    }
}
