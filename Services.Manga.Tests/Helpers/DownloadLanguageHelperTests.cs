using Common.Tests;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;
using Services.Manga.Helpers;

namespace Services.Manga.Tests.Helpers;

public class DownloadLanguageHelperTests : TrangaTest
{
    [Fact]
    public async Task RefetchChapters_RemovesPendingChaptersAndKeepsDownloadedOnes()
    {
        await using MangaContext context = MangaContextFactory.Create();
        (DbManga manga, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        await TestDataBuilder.SeedMangaDownloadLink(context, manga, priority: 1, ct: ct);
        DbMangaDownloadLinks inUse = await TestDataBuilder.SeedMangaDownloadLink(context, manga, priority: 0, ct: ct);
        DbChapter downloaded = await TestDataBuilder.SeedChapter(context, manga, "1", ct);
        await TestDataBuilder.SeedChapterDownloadLink(context, downloaded, downloaded: true, ct: ct);
        DbChapter pending = await TestDataBuilder.SeedChapter(context, manga, "2", ct);
        await TestDataBuilder.SeedChapterDownloadLink(context, pending, downloaded: false, ct: ct);
        RecordingEventPublisher events = new();

        await context.RefetchChapters([manga.MangaId], events.Publisher, ct);

        await using MangaContext after = MangaContextFactory.Reopen(context);
        Assert.Equal(downloaded.ChapterId, (await after.Chapters.SingleAsync(ct)).ChapterId);
        Assert.Equal(downloaded.ChapterId, (await after.ChapterDownloadLinks.SingleAsync(ct)).ChapterId);
        Assert.Contains(inUse.DownloadLinkId.ToString(), Assert.Single(events.Published));
    }

    [Fact]
    public async Task RefetchChapters_LeavesAMangaWithoutMatchedDownloadLinkAlone()
    {
        await using MangaContext context = MangaContextFactory.Create();
        (DbManga manga, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        await TestDataBuilder.SeedMangaDownloadLink(context, manga, matched: false, ct: ct);
        await TestDataBuilder.SeedChapter(context, manga, ct: ct);
        RecordingEventPublisher events = new();

        await context.RefetchChapters([manga.MangaId], events.Publisher, ct);

        Assert.Single(await context.Chapters.ToListAsync(ct));
        Assert.Empty(events.Published);
    }
}
