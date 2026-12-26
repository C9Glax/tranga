using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Services.Manga.Database;
using Services.Manga.Database.Helpers;

namespace Services.Manga.Features.Settings;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class GetBehaviorSettingsEndpoint
{
    /// <summary>
    /// Get the Behavior-Settings
    /// </summary>
    /// <returns>The current Behavior-Settings</returns>
    /// <response code="200">The current Behavior-Settings</response>
    public static async Task<Ok<BehaviorSettings>> Handle([FromServices]MangaContext mangaContext, CancellationToken ct) =>
        TypedResults.Ok(new BehaviorSettings(Common.Settings.Settings.AllowNSFW, Common.Settings.Settings.AllowNSFWLocked,
            Common.Settings.Settings.ChapterNamingScheme, Common.Settings.Settings.ChapterNamingSchemeLocked,
            (await mangaContext.GetDownloadLanguage(ct)).Name));

    /// <summary>
    /// Behavior-Settings
    /// </summary>
    /// <param name="AllowNsfw">Whether NSFW content is allowed in search results</param>
    /// <param name="AllowNsfwLocked">Whether <paramref name="AllowNsfw"/> is fixed by the <c>AllowNSFW</c> environment variable and cannot be changed</param>
    /// <param name="ChapterNamingScheme">How chapter files are named</param>
    /// <param name="ChapterNamingSchemeLocked">Whether <paramref name="ChapterNamingScheme"/> is fixed by the <c>ChapterNamingScheme</c> environment variable and cannot be changed</param>
    /// <param name="DownloadLanguage">The language chapters are downloaded in, unless a Manga overrides it</param>
    public sealed record BehaviorSettings(bool AllowNsfw, bool AllowNsfwLocked, string ChapterNamingScheme, bool ChapterNamingSchemeLocked,
        string DownloadLanguage);
}
