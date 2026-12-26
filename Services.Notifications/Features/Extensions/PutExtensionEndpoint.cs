using Extensions.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Services.Notifications.Database;
using Services.Notifications.Entities;
using Services.Notifications.Helpers;

namespace Services.Notifications.Features.Extensions;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
public abstract class PutExtensionEndpoint
{
    /// <summary>
    /// Add a notification extension.
    /// </summary>
    /// <returns>The created extension</returns>
    /// <response code="200">The created extension</response>
    /// <response code="400">Extension could not be created</response>
    public static Task<Results<Ok<NotificationExtension>, BadRequest>> Handle(NotificationsContext ctx, [FromBody]PutExtensionRequest req, ILogger<PutExtensionEndpoint> logger, CancellationToken ct) =>
        Add(ctx, req, logger, ct);

    /// <summary>
    /// Sends a test notification and stores the extension only if that worked.
    /// </summary>
    internal static async Task<Results<Ok<NotificationExtension>, BadRequest>> Add(NotificationsContext ctx, PutExtensionRequest req, ILogger logger, CancellationToken ct, HttpClient? client = null)
    {
        // An empty URL would make apprise-api fall back to the URLs configured on the server.
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.ServiceUrl))
            return TypedResults.BadRequest();

        DbNotificationExtension extension = new DbAppriseExtension(req.Name, req.ServiceUrl);

        try
        {
            await extension.CreateNotificationExtension(client).SendNotification(new Notification("Tranga is here!", Text: "Tranga can now send you notifications!"), ct);
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !ct.IsCancellationRequested)
        {
            // The service URL contains credentials, keep it out of the log.
            logger.LogWarning(e, "Test notification for extension {Name} failed", req.Name);
            return TypedResults.BadRequest();
        }

        await ctx.NotificationExtensions.AddAsync(extension, ct);
        await ctx.SaveChangesAsync(ct);

        NotificationExtension result = new ()
        {
            Id = extension.Id,
            Name = extension.Name,
            Type = extension.Type
        };
        return TypedResults.Ok(result);
    }

    /// <summary>Request to add a notification extension.</summary>
    /// <param name="Name">The user-assigned display name for the new extension instance.</param>
    /// <param name="ServiceUrl">The Apprise URL identifying the notification channel and its configuration.</param>
    public record PutExtensionRequest(string Name, string ServiceUrl);
}
