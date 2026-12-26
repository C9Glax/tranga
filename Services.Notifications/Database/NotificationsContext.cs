using Common.Database;
using Extensions;
using Microsoft.EntityFrameworkCore;

namespace Services.Notifications.Database;

/// <summary>
/// EF Core database context for <c>Services.Notifications</c>, persisting configured notification extensions.
/// </summary>
public sealed class NotificationsContext : TrangaDbContext<NotificationsContext>
{
    /// <summary>Connects to Postgres; used by the EF Core tooling.</summary>
    public NotificationsContext() { }

    /// <summary>Uses the given <paramref name="options"/>, as configured by dependency injection or by tests.</summary>
    public NotificationsContext(DbContextOptions<NotificationsContext> options) : base(options) { }

    /// <summary>The configured notification extensions, stored using table-per-hierarchy discrimination on <see cref="DbNotificationExtension.Type"/>.</summary>
    public DbSet<DbNotificationExtension> NotificationExtensions { get; init; }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DbNotificationExtension>()
            .HasDiscriminator<NotificationExtensionType>(e => e.Type)
            .HasValue<DbAppriseExtension>(NotificationExtensionType.Apprise);
    }
}