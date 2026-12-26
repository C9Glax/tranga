using Common.Services.Events;
using Common.Services.Events.Events;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;

namespace Services.Manga.Helpers;

internal static class DownloadLanguageHelper
{
    /// <summary>
    /// Call after the download language of these manga changed. Their chapters that are not downloaded yet are removed
    /// and fetched again; downloaded chapters stay. A manga without a matched download link is left alone, as its
    /// chapters could not be fetched again.
    /// </summary>
    public static async Task RefetchChapters(this MangaContext mangaContext, Guid[] mangaIds, EventPublisher eventPublisher,
        CancellationToken ct)
    {
        List<DbMangaDownloadLinks> matched = await mangaContext.MangaDownloadLinks
            .Where(l => l.Matched && mangaIds.Contains(l.MangaId))
            .ToListAsync(ct);
        // The link of each manga that GetMangaChaptersTask fetches from.
        DbMangaDownloadLinks[] inUse = matched.GroupBy(l => l.MangaId).Select(g => g.MinBy(l => l.Priority)!).ToArray();
        Guid[] refetched = inUse.Select(l => l.MangaId).ToArray();

        List<DbChapter> pending = await mangaContext.Chapters
            .Include(c => c.DownloadLinks)
            .Where(c => refetched.Contains(c.MangaId) && c.DownloadLinks!.All(l => l.FileId == null))
            .ToListAsync(ct);
        mangaContext.Chapters.RemoveRange(pending);
        await mangaContext.SaveChangesAsync(ct);

        foreach (DbMangaDownloadLinks link in inUse)
            await eventPublisher.PublishAsync(new DownloadLinkModifiedEvent(link.DownloadLinkId), ct);
    }
}
