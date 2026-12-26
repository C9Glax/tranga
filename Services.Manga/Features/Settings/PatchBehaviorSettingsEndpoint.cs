using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;

namespace Services.Manga.Features.Settings;

/// <summary>
/// <inheritdoc cref="Handle"/>
/// </summary>
internal abstract class PatchBehaviorSettingsEndpoint
{
    /// <summary>
    /// Update the Behavior-Settings
    /// </summary>
    /// <param name="mangaContext"></param>
    /// <param name="req"></param>
    /// <param name="ct"></param>
    /// <response code="200">Settings have been updated</response>
    /// <response code="409">A setting is fixed by an environment variable and cannot be changed; nothing is saved</response>
    public static async Task<Results<Ok, Conflict<string>>> Handle([FromServices]MangaContext mangaContext, [FromBody]PatchBehaviorSettingsRequest req, CancellationToken ct)
    {
        if (req.AllowNsfw is not null && Common.Settings.Settings.AllowNSFWLocked)
            return TypedResults.Conflict("AllowNSFW is set through the AllowNSFW environment variable and cannot be changed.");
        if (req.ChapterNamingScheme is not null && Common.Settings.Settings.ChapterNamingSchemeLocked)
            return TypedResults.Conflict("ChapterNamingScheme is set through the ChapterNamingScheme environment variable and cannot be changed.");

        if (req.AllowNsfw is { } allowNsfw)
            await Store(mangaContext, DbSetting.AllowNsfwKey, allowNsfw.ToString(), ct);
        if (req.ChapterNamingScheme is { } chapterNamingScheme)
            await Store(mangaContext, DbSetting.ChapterNamingSchemeKey, chapterNamingScheme, ct);
        await mangaContext.SaveChangesAsync(ct);

        if (req.AllowNsfw is { } appliedAllowNsfw)
            Common.Settings.Settings.AllowNSFW = appliedAllowNsfw;
        if (req.ChapterNamingScheme is { } appliedScheme)
            Common.Settings.Settings.ChapterNamingScheme = appliedScheme;
        return TypedResults.Ok();
    }

    private static async Task Store(MangaContext mangaContext, string key, string value, CancellationToken ct)
    {
        if (await mangaContext.Settings.FirstOrDefaultAsync(s => s.Key == key, ct) is { } existing)
            existing.Value = value;
        else
            await mangaContext.Settings.AddAsync(new DbSetting { Key = key, Value = value }, ct);
    }

    /// <summary>
    /// Used in <see cref="PatchBehaviorSettingsEndpoint"/>. Leave a setting out to keep its current value.
    /// </summary>
    /// <param name="AllowNsfw">Whether NSFW content is allowed in search results</param>
    /// <param name="ChapterNamingScheme">How chapter files are named: <c>%V</c> volume, <c>%C</c> chapter, <c>%T</c> title,
    /// <c>?X(...)</c> is kept only if <c>%X</c> has a value</param>
    public sealed record PatchBehaviorSettingsRequest(bool? AllowNsfw = null, string? ChapterNamingScheme = null) : IValidatableObject
    {
        private const int MaxChapterNamingSchemeLength = 200;

        private static readonly Regex VolumeAndTitleBlocks = new(@"\?[VT]\(.*?\)", RegexOptions.Compiled);

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ChapterNamingScheme is null)
                yield break;

            if (ChapterNamingScheme.Length > MaxChapterNamingSchemeLength)
                yield return new ValidationResult($"The chapter naming scheme can be at most {MaxChapterNamingSchemeLength} characters long.",
                    [nameof(ChapterNamingScheme)]);
            // Chapter files are overwritten on a name clash, so the number has to be in every name, also for a chapter
            // without a volume and a title.
            else if (!VolumeAndTitleBlocks.Replace(ChapterNamingScheme, string.Empty).Contains("%C"))
                yield return new ValidationResult("The chapter naming scheme needs %C outside of ?V(...) and ?T(...).",
                    [nameof(ChapterNamingScheme)]);
        }
    }
}
