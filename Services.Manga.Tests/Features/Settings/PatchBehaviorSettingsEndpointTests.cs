using System.ComponentModel.DataAnnotations;
using Common.Tests;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Services.Manga.Database;
using Services.Manga.Features.Settings;
using Services.Manga.Tests.Helpers;

namespace Services.Manga.Tests.Features.Settings;

// Settings holds static mutable state shared across the whole test process, so each test restores the value it changed.
[Collection(nameof(Common.Settings.Settings))]
public class PatchBehaviorSettingsEndpointTests : TrangaTest
{
    private Task<Results<Ok, Conflict<string>>> Patch(MangaContext context, PatchBehaviorSettingsEndpoint.PatchBehaviorSettingsRequest request) =>
        PatchBehaviorSettingsEndpoint.Handle(context, new RecordingEventPublisher().Publisher, request, ct);

    [Fact]
    public async Task PatchBehaviorSettings_PersistsAndAppliesValue()
    {
        Assert.SkipWhen(Common.Settings.Settings.AllowNSFWLocked, "AllowNSFW is locked by the environment variable.");
        bool original = Common.Settings.Settings.AllowNSFW;
        try
        {
            await using MangaContext context = MangaContextFactory.Create();

            Results<Ok, Conflict<string>> result = await Patch(context, new(AllowNsfw: true));

            Assert.IsType<Ok>(result.Result);
            Assert.True(Common.Settings.Settings.AllowNSFW);
            Assert.Equal("True", (await context.Settings.SingleAsync(s => s.Key == DbSetting.AllowNsfwKey, ct)).Value);

            result = await Patch(context, new(AllowNsfw: false));

            Assert.IsType<Ok>(result.Result);
            Assert.False(Common.Settings.Settings.AllowNSFW);
            Assert.Equal("False", (await context.Settings.SingleAsync(s => s.Key == DbSetting.AllowNsfwKey, ct)).Value);
        }
        finally
        {
            Common.Settings.Settings.AllowNSFW = original;
        }
    }

    [Fact]
    public async Task PatchBehaviorSettings_WithoutValue_ChangesNothing()
    {
        await using MangaContext context = MangaContextFactory.Create();
        bool original = Common.Settings.Settings.AllowNSFW;

        Results<Ok, Conflict<string>> result = await Patch(context, new());

        Assert.IsType<Ok>(result.Result);
        Assert.Equal(original, Common.Settings.Settings.AllowNSFW);
        Assert.Empty(await context.Settings.ToListAsync(ct));
    }

    [Fact]
    public async Task PatchBehaviorSettings_DownloadLanguage_RefetchesMangaWithoutTheirOwnLanguage()
    {
        await using MangaContext context = MangaContextFactory.Create();
        (DbManga following, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        (DbManga overridden, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        overridden.DownloadLanguage = "fr";
        foreach (DbManga manga in new[] { following, overridden })
        {
            await TestDataBuilder.SeedMangaDownloadLink(context, manga, ct: ct);
            await TestDataBuilder.SeedChapter(context, manga, ct: ct);
        }
        RecordingEventPublisher events = new();

        await PatchBehaviorSettingsEndpoint.Handle(context, events.Publisher, new(DownloadLanguage: "de"), ct);

        Assert.Equal("de", (await context.Settings.SingleAsync(s => s.Key == DbSetting.DownloadLanguageKey, ct)).Value);
        Assert.Equal(overridden.MangaId, (await context.Chapters.SingleAsync(ct)).MangaId);
        Assert.Single(events.Published);
    }

    [Fact]
    public async Task PatchBehaviorSettings_UnchangedDownloadLanguage_KeepsChapters()
    {
        await using MangaContext context = MangaContextFactory.Create();
        (DbManga manga, _, _) = await TestDataBuilder.SeedMangaWithChosenMetadata(context, ct: ct);
        await TestDataBuilder.SeedMangaDownloadLink(context, manga, ct: ct);
        await TestDataBuilder.SeedChapter(context, manga, ct: ct);
        RecordingEventPublisher events = new();

        await PatchBehaviorSettingsEndpoint.Handle(context, events.Publisher, new(DownloadLanguage: "en"), ct);

        Assert.Single(await context.Chapters.ToListAsync(ct));
        Assert.Empty(events.Published);
    }

    [Fact]
    public async Task PatchBehaviorSettings_Returns409WhenLockedByEnvironmentVariable()
    {
        Assert.SkipUnless(Common.Settings.Settings.AllowNSFWLocked, "AllowNSFW is not set through the environment variable.");
        await using MangaContext context = MangaContextFactory.Create();
        bool original = Common.Settings.Settings.AllowNSFW;

        Results<Ok, Conflict<string>> result = await Patch(context, new(AllowNsfw: !original, DownloadLanguage: "de"));

        Assert.IsType<Conflict<string>>(result.Result);
        Assert.Equal(original, Common.Settings.Settings.AllowNSFW);
        Assert.Empty(await context.Settings.ToListAsync(ct));
    }

    [Fact]
    public async Task PatchBehaviorSettings_PersistsAndAppliesChapterNamingScheme()
    {
        Assert.SkipWhen(Common.Settings.Settings.ChapterNamingSchemeLocked, "ChapterNamingScheme is locked by the environment variable.");
        string original = Common.Settings.Settings.ChapterNamingScheme;
        try
        {
            await using MangaContext context = MangaContextFactory.Create();

            foreach (string scheme in new[] { "%C - %T", "?V(%V.)%C" })
            {
                Results<Ok, Conflict<string>> result = await Patch(context, new(ChapterNamingScheme: scheme));

                Assert.IsType<Ok>(result.Result);
                Assert.Equal(scheme, Common.Settings.Settings.ChapterNamingScheme);
                Assert.Equal(scheme, (await context.Settings.SingleAsync(ct)).Value);
            }
        }
        finally
        {
            Common.Settings.Settings.ChapterNamingScheme = original;
        }
    }

    [Fact]
    public async Task PatchBehaviorSettings_Returns409WhenChapterNamingSchemeIsLocked()
    {
        Assert.SkipUnless(Common.Settings.Settings.ChapterNamingSchemeLocked, "ChapterNamingScheme is not set through the environment variable.");
        await using MangaContext context = MangaContextFactory.Create();
        string original = Common.Settings.Settings.ChapterNamingScheme;
        bool originalAllowNsfw = Common.Settings.Settings.AllowNSFW;

        Results<Ok, Conflict<string>> result = await Patch(context, new(AllowNsfw: !originalAllowNsfw, ChapterNamingScheme: "%C"));

        Assert.IsType<Conflict<string>>(result.Result);
        Assert.Equal(original, Common.Settings.Settings.ChapterNamingScheme);
        Assert.Equal(originalAllowNsfw, Common.Settings.Settings.AllowNSFW);
        Assert.Empty(await context.Settings.ToListAsync(ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("%C")]
    [InlineData("?V(Vol. %V ) Ch. %C?T( - %T)")]
    [InlineData("?C(Ch. %C)")]
    public void PatchBehaviorSettingsRequest_AcceptsChapterNamingScheme(string? scheme)
    {
        Assert.Empty(Validate(scheme));
    }

    [Theory]
    [InlineData("")]
    [InlineData("%T")]
    [InlineData("?V(%V %C)")]
    [InlineData("?T(%C - %T)")]
    public void PatchBehaviorSettingsRequest_RejectsChapterNamingSchemeThatCanLoseTheChapterNumber(string scheme)
    {
        Assert.Single(Validate(scheme));
    }

    [Fact]
    public void PatchBehaviorSettingsRequest_RejectsTooLongChapterNamingScheme()
    {
        Assert.Empty(Validate("%C" + new string('a', 198)));
        Assert.Single(Validate("%C" + new string('a', 199)));
    }

    private static List<ValidationResult> Validate(string? scheme)
    {
        PatchBehaviorSettingsEndpoint.PatchBehaviorSettingsRequest request = new(ChapterNamingScheme: scheme);
        List<ValidationResult> problems = [];
        Validator.TryValidateObject(request, new ValidationContext(request), problems, validateAllProperties: true);
        return problems;
    }
}
