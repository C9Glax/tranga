using Common.Tests;
using Services.Manga.Database;
using Services.Manga.Database.Helpers;

namespace Services.Manga.Tests.Helpers;

public class MangaContextHelperTests : TrangaTest
{
    [Fact]
    public async Task GetDownloadLanguage_IsEnglishWhileNothingIsStored()
    {
        await using MangaContext context = MangaContextFactory.Create();

        Assert.Equal("en", (await context.GetDownloadLanguage(TestDataBuilder.NewManga(), ct)).Name);
    }

    [Fact]
    public async Task GetDownloadLanguage_PrefersTheMangasLanguageOverTheStoredOne()
    {
        await using MangaContext context = MangaContextFactory.Create();
        await context.AddAsync(new DbSetting { Key = DbSetting.DownloadLanguageKey, Value = "de" }, ct);
        await context.SaveChangesAsync(ct);
        DbManga manga = TestDataBuilder.NewManga();

        Assert.Equal("de", (await context.GetDownloadLanguage(manga, ct)).Name);

        manga.DownloadLanguage = "pt-BR";
        Assert.Equal("pt-BR", (await context.GetDownloadLanguage(manga, ct)).Name);
    }
}
