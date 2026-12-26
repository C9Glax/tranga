using Microsoft.EntityFrameworkCore;
using Services.Notifications.Database;

namespace Services.Notifications.Tests.Helpers;

/// <summary>
/// Creates isolated <see cref="NotificationsContext"/> instances backed by a per-call temp-file Sqlite database,
/// like Services.Libraries.Tests/Helpers/LibrariesContextFactory.cs.
/// </summary>
public static class NotificationsContextFactory
{
    private static readonly string RootDirectory = Path.Combine(Path.GetTempPath(), "TrangaTests", "Services.Notifications.Tests");

    public static NotificationsContext Create()
    {
        Directory.CreateDirectory(RootDirectory);
        string dbPath = Path.Combine(RootDirectory, $"{Guid.NewGuid():N}.db");
        DbContextOptions<NotificationsContext> options = new DbContextOptionsBuilder<NotificationsContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        NotificationsContext context = new(options);
        context.Database.EnsureCreated();
        return context;
    }
}
