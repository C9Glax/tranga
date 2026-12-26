using Extensions;
using Extensions.Extensions.AppriseExtensions;
using Services.Notifications.Database;

namespace Services.Notifications.Helpers;

internal static class NotificationExtensionExtensions
{
    public static INotificationExtension CreateNotificationExtension(this DbNotificationExtension extension, HttpClient? client = null) =>
        extension switch
        {
            DbAppriseExtension apprise => new AppriseExtension(apprise.ServiceUrl, client),
            _ => throw new NotImplementedException()
        };
}
