using Common.Datatypes;
using Common.Settings;
using Microsoft.EntityFrameworkCore;

namespace Services.Manga.Database.Helpers;

/// <summary>
/// Query helpers for <see cref="MangaContext"/>.
/// </summary>
public static class MangaContextHelper
{
    /// <summary>
    /// Retrieves the currently chosen metadata entry (<c>Chosen == true</c>) for the given manga, if one exists.
    /// </summary>
    /// <param name="mangaContext">The database context to query.</param>
    /// <param name="mangaId">The identifier of the manga whose chosen metadata entry to look up.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The chosen metadata entry, or <see langword="null"/> if none is set.</returns>
    public static async Task<DbMangaMetadataEntries?> GetManga(this global::Services.Manga.Database.MangaContext mangaContext, Guid mangaId, CancellationToken ct) =>
        await mangaContext.MangaMetadataEntries
            .Where(m => m.MangaId == mangaId)
            .FirstOrDefaultAsync(s => s.Chosen == true, ct);

    /// <summary>
    /// Applies the saved chapter naming scheme to <see cref="Common.Settings.Settings.ChapterNamingScheme"/>, unless
    /// that is locked by its environment variable.
    /// </summary>
    /// <param name="mangaContext">The database context to query.</param>
    /// <param name="ct">Cancellation token.</param>
    public static async Task LoadChapterNamingScheme(this global::Services.Manga.Database.MangaContext mangaContext, CancellationToken ct)
    {
        if (!Common.Settings.Settings.ChapterNamingSchemeLocked
            && await mangaContext.Settings.FirstOrDefaultAsync(s => s.Key == DbSetting.ChapterNamingSchemeKey, ct) is { } scheme)
            Common.Settings.Settings.ChapterNamingScheme = scheme.Value;
    }

    /// <summary>
    /// The global download language: the stored setting, or <see cref="Settings.DefaultDownloadLanguage"/>.
    /// </summary>
    public static async Task<Language> GetDownloadLanguage(this global::Services.Manga.Database.MangaContext mangaContext, CancellationToken ct) =>
        new((await mangaContext.Settings.FirstOrDefaultAsync(s => s.Key == DbSetting.DownloadLanguageKey, ct))?.Value
            ?? Settings.DefaultDownloadLanguage);

    /// <summary>
    /// The language chapters of <paramref name="manga"/> are downloaded in: its own, or else the global one.
    /// </summary>
    public static async Task<Language> GetDownloadLanguage(this global::Services.Manga.Database.MangaContext mangaContext, DbManga manga, CancellationToken ct) =>
        manga.DownloadLanguage is { } language ? new Language(language) : await mangaContext.GetDownloadLanguage(ct);
}
