using Common.Datatypes;
using Extensions;
using Extensions.Data;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;
using Services.Manga.Database.Helpers;
using Services.Manga.Helpers;
using Services.Tasks.TaskTypes;

namespace Services.Tasks.Tasks;

/// <summary>
/// Retrieves the <see cref="DbChapterDownloadLink"/> from the <see cref="IDownloadExtension"/> with the highest Priority for the <see cref="DbManga"/>
/// </summary>
/// <param name="mangaId">ID of the manga</param>
internal sealed class GetMangaChaptersTask(Guid mangaId) : RunOnceTask(GetMangaChaptersTask.TaskTypeIdValue), IMangaTask
{
    internal static readonly Guid TaskTypeIdValue = Guid.Parse("571a5bad-d955-4bf0-b75d-d1dcf54f8e69");

    public Guid MangaId { get; init; } = mangaId;
    
    private MangaContext _ctx = null!;
    
    protected override async Task RunAsync(IServiceScope scope, ILogger logger, CancellationToken stoppingToken)
    {
        logger.LogDebug("Fetching chapters for Manga {MangaId}...", MangaId);
        if (await _ctx.Mangas.Include(m => m.DownloadLinks).SingleOrDefaultAsync(m => m.MangaId == MangaId, stoppingToken) is not { } manga)
        {
            logger.LogError("Could not find Manga {MangaId}", MangaId);
            HasFailed = true;
            return;
        }

        if (manga.DownloadLinks!.Where(d => d.Matched).MinBy(d => d.Priority)?.DownloadLink is not { } link)
        {
            logger.LogWarning("Manga {MangaId} has no matched DownloadLink, no chapters fetched.", MangaId);
            return;
        }
        logger.LogDebug("Got {DownloadExtension} {Identifier}.", link.DownloadExtension, link.Identifier);

        if (DownloadExtensionsCollection.GetExtension(link.DownloadExtension) is not { } extension)
        {
            logger.LogError("Could not find {ExtensionType} {DownloadExtension} of Manga {MangaId}",
                nameof(IDownloadExtension), link.DownloadExtension, MangaId);
            HasFailed = true;
            return;
        }

        Language language = await _ctx.GetDownloadLanguage(manga, stoppingToken);
        logger.LogDebug("Getting chapters in {Language}...", language);
        List<ChapterInfo>? chapters;
        try
        {
            chapters = await extension.GetChapters(link.ToMangaInfo(), language, stoppingToken);
        }
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(e, "Fetching chapters of Manga {MangaId} via {DownloadExtension} {Identifier} ({Url}) threw.",
                MangaId, extension.Name, link.Identifier, link.Url);
            throw;
        }

        if (chapters is null)
        {
            logger.LogError("Could not get chapters of Manga {MangaId} via {DownloadExtension} {Identifier} ({Url})!",
                MangaId, extension.Name, link.Identifier, link.Url);
            HasFailed = true;
            return;
        }
        logger.LogDebug("Got {ChapterCount} chapters...", chapters.Count);

        (int addedChapters, int addedLinks, int skippedExisting) = await MergeChaptersAsync(_ctx, manga, chapters, logger, stoppingToken);

        try
        {
            await _ctx.SaveChangesAsync(stoppingToken);
        }
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(e,
                "Manga {MangaId}: failed saving {addedChapters} new Chapters and {addedLinks} new DownloadLinks.",
                MangaId, addedChapters, addedLinks);
            throw;
        }

        logger.LogInformation(
            "Manga {MangaId}: added {addedChapters} new Chapters, {addedLinks} new DownloadLinks, skipped {skippedExisting} existing.",
            MangaId, addedChapters, addedLinks, skippedExisting);
    }

    /// <summary>
    /// Adds the given <paramref name="chapters"/> to the <paramref name="ctx"/> (without saving).
    /// A <see cref="DbChapterDownloadLink"/> is attached to an existing/previously added <see cref="DbChapter"/> with the same
    /// Number only if that chapter has no link for the same extension yet (the key is ChapterId + DownloadExtension);
    /// otherwise (e.g. extras without a number that share a fallback number) a separate <see cref="DbChapter"/> is created.
    /// Links added during this run are not visible to database queries yet, so they are tracked in memory to keep the
    /// same chapter from receiving two links for one extension (also when the chapter was loaded from the database).
    /// <para>
    /// The number of a downloaded chapter whose identifier the extension no longer lists (e.g. it was downloaded in
    /// another language) is taken: adding it again would show it twice and could overwrite its file.
    /// </para>
    /// </summary>
    internal static async Task<(int AddedChapters, int AddedLinks, int SkippedExisting)> MergeChaptersAsync(
        MangaContext ctx, DbManga manga, IReadOnlyCollection<ChapterInfo> chapters, ILogger logger, CancellationToken ct)
    {
        int addedLinks = 0, addedChapters = 0, skippedExisting = 0;
        Guid[] extensions = chapters.Select(c => c.ExtensionIdentifier).Distinct().ToArray();
        string[] listed = chapters.Select(c => c.Identifier).ToArray();
        HashSet<string> downloadedNumbers = (await ctx.Chapters
            .Where(c => c.MangaId == manga.MangaId &&
                        c.DownloadLinks!.Any(l => l.FileId != null) &&
                        c.DownloadLinks!.Any(l => extensions.Contains(l.DownloadExtension) && !listed.Contains(l.Identifier)))
            .Select(c => c.Number)
            .ToListAsync(ct)).ToHashSet();
        // Chapters and links added during this run are not visible to database queries yet.
        List<DbChapter> batch = [];
        HashSet<(Guid Extension, string Identifier)> batchLinks = [];
        // (ChapterId, DownloadExtension) keys of the links added during this run, for new and already existing chapters.
        HashSet<(Guid ChapterId, Guid Extension)> addedChapterLinks = [];

        foreach (ChapterInfo info in chapters)
        {
            logger.LogTrace("Processing chapter {Number} '{Title}' ({Identifier}) from {Extension}...", info.Number,
                info.Title, info.Identifier, info.ExtensionIdentifier);
            if (downloadedNumbers.Contains(info.Number) ||
                batchLinks.Contains((info.ExtensionIdentifier, info.Identifier)) ||
                await ctx.ChapterDownloadLinks.AnyAsync(
                    d => d.DownloadExtension == info.ExtensionIdentifier && d.Identifier == info.Identifier, ct))
            {
                logger.LogTrace("Skipping {Extension} {Identifier}, chapter {Number} already exists.",
                    info.ExtensionIdentifier, info.Identifier, info.Number);
                skippedExisting++;
                continue;
            }
            batchLinks.Add((info.ExtensionIdentifier, info.Identifier));

            // Insert DownloadLinks into chapters that already exist and do not have a link for this extension yet
            DbChapter? target = batch.FirstOrDefault(c =>
                c.Number == info.Number && !addedChapterLinks.Contains((c.ChapterId, info.ExtensionIdentifier)));
            if (target is null)
            {
                // Chapters that already got a link for this extension in this run, the database does not know about them yet.
                List<Guid> taken = addedChapterLinks.Where(l => l.Extension == info.ExtensionIdentifier)
                    .Select(l => l.ChapterId).ToList();
                target = await ctx.Chapters.FirstOrDefaultAsync(c =>
                    c.MangaId == manga.MangaId && c.Number == info.Number && !taken.Contains(c.ChapterId) &&
                    !c.DownloadLinks!.Any(l => l.DownloadExtension == info.ExtensionIdentifier), ct);
            }

            if (target is not null)
            {
                DbChapterDownloadLink newLink = info.ToChapterDownloadLink(target);
                await ctx.AddAsync(newLink, ct);
                addedChapterLinks.Add((target.ChapterId, info.ExtensionIdentifier));
                logger.LogDebug("Added DownloadLink {Identifier} to Chapter {ChapterId} (Number {Number}).",
                    info.Identifier, target.ChapterId, info.Number);
                addedLinks++;
            }
            else
            {
                DbChapter chapter = info.ToChapter(manga).CreateAndAddChapterDownloadLink(info);
                await ctx.AddAsync(chapter, ct);
                batch.Add(chapter);
                addedChapterLinks.Add((chapter.ChapterId, info.ExtensionIdentifier));
                logger.LogDebug("Added Chapter {ChapterId} (Number {Number}, Title '{Title}') with DownloadLink {Identifier}.",
                    chapter.ChapterId, info.Number, info.Title, info.Identifier);
                addedChapters++;
            }
        }

        return (addedChapters, addedLinks, skippedExisting);
    }

    protected override void RefreshScope(IServiceScope scope)
    {
        _ctx = scope.ServiceProvider.GetRequiredService<MangaContext>();
    }

    public override string ToString() => $"{base.ToString()} - Manga {MangaId}";
}