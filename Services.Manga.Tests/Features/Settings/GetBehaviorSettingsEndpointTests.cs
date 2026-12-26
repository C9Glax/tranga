using Common.Tests;
using Microsoft.AspNetCore.Http.HttpResults;
using Services.Manga.Database;
using Services.Manga.Features.Settings;
using Services.Manga.Tests.Helpers;

namespace Services.Manga.Tests.Features.Settings;

[Collection(nameof(Common.Settings.Settings))] // changes static Settings, so not in parallel with the PATCH tests
public class GetBehaviorSettingsEndpointTests : TrangaTest
{
    [Fact]
    public async Task GetBehaviorSettings_ReflectsCurrentSettings()
    {
        await using MangaContext context = MangaContextFactory.Create();
        await context.AddAsync(new DbSetting { Key = DbSetting.DownloadLanguageKey, Value = "de" }, ct);
        await context.SaveChangesAsync(ct);
        bool original = Common.Settings.Settings.AllowNSFW;
        try
        {
            if (!Common.Settings.Settings.AllowNSFWLocked)
                Common.Settings.Settings.AllowNSFW = true;

            Ok<GetBehaviorSettingsEndpoint.BehaviorSettings> result = await GetBehaviorSettingsEndpoint.Handle(context, ct);

            Assert.Equal(Common.Settings.Settings.AllowNSFW, result.Value!.AllowNsfw);
            Assert.Equal(Common.Settings.Settings.AllowNSFWLocked, result.Value.AllowNsfwLocked);
            Assert.Equal(Common.Settings.Settings.ChapterNamingScheme, result.Value.ChapterNamingScheme);
            Assert.Equal(Common.Settings.Settings.ChapterNamingSchemeLocked, result.Value.ChapterNamingSchemeLocked);
            Assert.Equal("de", result.Value.DownloadLanguage);
        }
        finally
        {
            if (!Common.Settings.Settings.AllowNSFWLocked)
                Common.Settings.Settings.AllowNSFW = original;
        }
    }
}
