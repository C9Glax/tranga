using Common.Tests;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;
using Services.Manga.Features.Manga;
using Services.Manga.Tests.Helpers;

namespace Services.Manga.Tests.Features.Manga;

public class PatchMangaDownloadLanguageEndpointTests : TrangaTest
{
    /// <summary>A manga with a matched download link and one chapter that is not downloaded yet.</summary>
    private async Task<DbManga> Seed(MangaContext context)
    {
        (DbManga manga, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        await TestDataBuilder.SeedMangaDownloadLink(context, manga, ct: ct);
        await TestDataBuilder.SeedChapter(context, manga, ct: ct);
        return manga;
    }

    private async Task Patch(MangaContext context, RecordingEventPublisher events, DbManga manga, string? language)
    {
        Results<Ok, NotFound> result = await PatchMangaDownloadLanguageEndpoint.Handle(context, events.Publisher, manga.MangaId,
            new PatchMangaDownloadLanguageEndpoint.PatchMangaDownloadLanguageRequest(language), ct);
        Assert.IsType<Ok>(result.Result);
    }

    [Fact]
    public async Task PatchMangaDownloadLanguage_Returns404ForUnknownManga()
    {
        await using MangaContext context = MangaContextFactory.Create();

        Results<Ok, NotFound> result = await PatchMangaDownloadLanguageEndpoint.Handle(context,
            new RecordingEventPublisher().Publisher, Guid.NewGuid(),
            new PatchMangaDownloadLanguageEndpoint.PatchMangaDownloadLanguageRequest("de"), ct);

        Assert.IsType<NotFound>(result.Result);
    }

    [Fact]
    public async Task PatchMangaDownloadLanguage_NewLanguage_StoresItAndRefetchesChapters()
    {
        await using MangaContext context = MangaContextFactory.Create();
        DbManga manga = await Seed(context);
        RecordingEventPublisher events = new();

        await Patch(context, events, manga, "de");

        await using MangaContext after = MangaContextFactory.Reopen(context);
        Assert.Equal("de", (await after.Mangas.SingleAsync(ct)).DownloadLanguage);
        Assert.Empty(await after.Chapters.ToListAsync(ct));
        Assert.Single(events.Published);
    }

    [Fact]
    public async Task PatchMangaDownloadLanguage_SameAsGlobal_KeepsChapters()
    {
        await using MangaContext context = MangaContextFactory.Create();
        DbManga manga = await Seed(context);
        RecordingEventPublisher events = new();

        await Patch(context, events, manga, "en");

        Assert.Single(await context.Chapters.ToListAsync(ct));
        Assert.Empty(events.Published);
    }

    [Fact]
    public async Task PatchMangaDownloadLanguage_Null_GoesBackToTheGlobalLanguage()
    {
        await using MangaContext context = MangaContextFactory.Create();
        DbManga manga = await Seed(context);
        manga.DownloadLanguage = "de";
        await context.SaveChangesAsync(ct);
        RecordingEventPublisher events = new();

        await Patch(context, events, manga, null);

        Assert.Null(manga.DownloadLanguage);
        Assert.Single(events.Published);
    }
}
