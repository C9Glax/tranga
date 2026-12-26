using System.ComponentModel.DataAnnotations;
using Common.Datatypes;
using Common.Services.Events;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;
using Services.Manga.Database.Helpers;
using Services.Manga.Helpers;

namespace Services.Manga.Features.Manga;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class PatchMangaDownloadLanguageEndpoint
{
    /// <summary>
    /// Set the download language of a Manga
    /// </summary>
    /// <remarks>
    /// If this changes the language chapters are downloaded in, chapters that are not downloaded yet are removed and
    /// fetched again in the new language. Downloaded chapters are kept.
    /// </remarks>
    /// <param name="mangaContext"></param>
    /// <param name="eventPublisher"></param>
    /// <param name="mangaId">ID of Manga</param>
    /// <param name="req"></param>
    /// <param name="ct"></param>
    /// <response code="200">Download language has been changed</response>
    /// <response code="404">Manga with requested ID does not exist</response>
    public static async Task<Results<Ok, NotFound>> Handle([FromServices]MangaContext mangaContext,
        [FromServices]EventPublisher eventPublisher, [FromRoute]Guid mangaId, [FromBody]PatchMangaDownloadLanguageRequest req,
        CancellationToken ct)
    {
        if (await mangaContext.Mangas.FirstOrDefaultAsync(m => m.MangaId == mangaId, ct) is not { } manga)
            return TypedResults.NotFound();

        Language previous = await mangaContext.GetDownloadLanguage(manga, ct);
        manga.DownloadLanguage = req.DownloadLanguage;
        await mangaContext.SaveChangesAsync(ct);

        if ((await mangaContext.GetDownloadLanguage(manga, ct)).Name != previous.Name)
            await mangaContext.RefetchChapters([mangaId], eventPublisher, ct);

        return TypedResults.Ok();
    }

    /// <summary>
    /// Used in <see cref="PatchMangaDownloadLanguageEndpoint"/>
    /// </summary>
    /// <param name="DownloadLanguage">Language code such as en, pt-BR or es-419. Null to use the global setting</param>
    public sealed record PatchMangaDownloadLanguageRequest(
        [StringLength(8, MinimumLength = 2), RegularExpression(Common.Settings.Settings.DownloadLanguagePattern)]
        string? DownloadLanguage);
}
