using Common.Tests;
using Extensions.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Services.Manga.Database;
using Services.Tasks.Tasks;
using Services.Tasks.TaskTypes;
using Services.Tasks.Tests.Helpers;

namespace Services.Tasks.Tests.Tasks;

public class GetMangaChaptersTaskTests : TrangaTest
{
    private static readonly Guid Extension = Guid.CreateVersion7();

    private static ChapterInfo Info(string number, string identifier, string? title = null) =>
        new(Extension, number, $"https://example.org{identifier}", identifier, Title: title);

    private async Task<(MangaContext Ctx, DbManga Manga)> Setup()
    {
        MangaContext ctx = MangaContextFactory.Create();
        DbManga manga = new() { Monitored = true };
        await ctx.Mangas.AddAsync(manga, ct);
        await ctx.SaveChangesAsync(ct);
        return (ctx, manga);
    }

    private async Task<(int Chapters, int Links, int Skipped)> Merge(MangaContext ctx, DbManga manga, params ChapterInfo[] infos)
    {
        (int chapters, int links, int skipped) =
            await GetMangaChaptersTask.MergeChaptersAsync(ctx, manga, infos, NoOpLogger.Instance, ct);
        await ctx.SaveChangesAsync(ct);
        return (chapters, links, skipped);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownManga_EndsFailed()
    {
        using IServiceScope scope = MangaContextFactory.CreateServices().CreateScope();
        GetMangaChaptersTask task = new(Guid.CreateVersion7());

        await task.ExecuteAsync(scope, NoOpLogger.Instance, ct);

        Assert.Equal(TaskState.Failed, task.Status);
    }

    [Fact]
    public async Task ExecuteAsync_NoMatchedDownloadLink_EndsCompleted()
    {
        using IServiceScope scope = MangaContextFactory.CreateServices().CreateScope();
        MangaContext ctx = scope.ServiceProvider.GetRequiredService<MangaContext>();
        DbManga manga = new() { Monitored = true };
        await ctx.Mangas.AddAsync(manga, ct);
        await ctx.SaveChangesAsync(ct);
        GetMangaChaptersTask task = new(manga.MangaId);

        await task.ExecuteAsync(scope, NoOpLogger.Instance, ct);

        Assert.Equal(TaskState.Completed, task.Status);
    }

    [Fact]
    public async Task MergeChaptersAsync_AddsNewChapters()
    {
        (MangaContext ctx, DbManga manga) = await Setup();

        Assert.Equal((2, 0, 0), await Merge(ctx, manga, Info("1", "/a"), Info("2", "/b")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_SkipsExistingLinks()
    {
        (MangaContext ctx, DbManga manga) = await Setup();
        await Merge(ctx, manga, Info("1", "/a"));

        Assert.Equal((1, 0, 1), await Merge(ctx, manga, Info("1", "/a"), Info("2", "/b")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
    }

    private async Task MarkDownloaded(MangaContext ctx)
    {
        DbFile file = new() { Path = "/downloads", Name = "chapter.cbz", MimeType = "application/zip" };
        await ctx.Files.AddAsync(file, ct);
        (await ctx.ChapterDownloadLinks.SingleAsync(ct)).FileId = file.FileId;
        await ctx.SaveChangesAsync(ct);
    }

    [Fact]
    public async Task MergeChaptersAsync_NumberDownloadedUnderAnUnlistedIdentifier_IsNotAddedAgain()
    {
        // e.g. chapter 1 was downloaded in the previous download language
        (MangaContext ctx, DbManga manga) = await Setup();
        await Merge(ctx, manga, Info("1", "/en-1"));
        await MarkDownloaded(ctx);

        Assert.Equal((1, 0, 1), await Merge(ctx, manga, Info("1", "/de-1"), Info("2", "/de-2")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
        Assert.Equal(2, await ctx.ChapterDownloadLinks.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_NumberDownloadedUnderAStillListedIdentifier_AddsTheOtherEntry()
    {
        (MangaContext ctx, DbManga manga) = await Setup();
        await Merge(ctx, manga, Info("5", "/five"));
        await MarkDownloaded(ctx);

        Assert.Equal((1, 0, 1), await Merge(ctx, manga, Info("5", "/five"), Info("5", "/ex", "ex")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_SameNumberFromSameExtension_CreatesSeparateChapter()
    {
        // e.g. an "ex" chapter without a number falling back to a number that is already taken by a real chapter.
        (MangaContext ctx, DbManga manga) = await Setup();
        await Merge(ctx, manga, Info("5", "/five"));

        // used to violate the (ChapterId, DownloadExtension) key
        Assert.Equal((2, 0, 0), await Merge(ctx, manga, Info("5", "/ex", "ex"), Info("6", "/six")));
        Assert.Equal(3, await ctx.Chapters.CountAsync(ct));
        Assert.Equal(3, await ctx.ChapterDownloadLinks.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_DuplicateNumbersWithinBatch_CreatesSeparateChapters()
    {
        (MangaContext ctx, DbManga manga) = await Setup();

        Assert.Equal((3, 0, 0),
            await Merge(ctx, manga, Info("3", "/three"), Info("3", "/ex1", "ex"), Info("3", "/ex2", "ex")));
        Assert.Equal(3, await ctx.Chapters.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_ExistingChapterWithoutLinks_DuplicateNumbersFromSameExtension_CreatesSeparateChapter()
    {
        // e.g. a source was removed and re-added: its chapters still exist, but without a link for the re-added extension,
        // and the source returns several entries (scanlation groups, extras) for the same number.
        (MangaContext ctx, DbManga manga) = await Setup();
        DbChapter existing = new() { MangaId = manga.MangaId, Number = "5" };
        await ctx.Chapters.AddAsync(existing, ct);
        await ctx.SaveChangesAsync(ct);

        // used to attach both links to the existing chapter, violating the (ChapterId, DownloadExtension) key
        Assert.Equal((1, 1, 0), await Merge(ctx, manga, Info("5", "/a"), Info("5", "/b")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
        Assert.Equal(2, await ctx.ChapterDownloadLinks.CountAsync(ct));
        Assert.Single(await ctx.ChapterDownloadLinks.Where(l => l.ChapterId == existing.ChapterId).ToListAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_ExistingChapterFromOtherExtension_DuplicateNumbersFromSameExtension_CreatesSeparateChapter()
    {
        (MangaContext ctx, DbManga manga) = await Setup();
        ChapterInfo other = new(Guid.CreateVersion7(), "5", "https://other.org/5", "/other5");
        await Merge(ctx, manga, other);

        Assert.Equal((1, 1, 0), await Merge(ctx, manga, Info("5", "/a"), Info("5", "/b")));
        Assert.Equal(2, await ctx.Chapters.CountAsync(ct));
        Assert.Equal(3, await ctx.ChapterDownloadLinks.CountAsync(ct));
    }

    [Fact]
    public async Task MergeChaptersAsync_SameNumberFromOtherExtension_AttachesLinkToExistingChapter()
    {
        (MangaContext ctx, DbManga manga) = await Setup();
        await Merge(ctx, manga, Info("1", "/a"));

        ChapterInfo other = new(Guid.CreateVersion7(), "1", "https://other.org/1", "/other1");
        Assert.Equal((0, 1, 0), await Merge(ctx, manga, other));
        Assert.Equal(1, await ctx.Chapters.CountAsync(ct));
        Assert.Equal(2, await ctx.ChapterDownloadLinks.CountAsync(ct));
    }
}
