using Common.Datatypes;
using Common.Helpers;
using Extensions.Data;
using Extensions.Extensions;

namespace Extensions.Tests.Extensions;

public sealed class MangaDexTests : DownloadExtensionTests<MangaDex>
{
    [Fact]
    public async Task MetadataSearchReturnsManga()
    {
        // https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga
        SearchQuery searchQuery = new ()
        {
            Title = "Official \"Test\" Manga"
        };
        List<MangaInfo>? searchResult = await _extension.SearchDownload(searchQuery, ct);
        Assert.NotNull(searchResult);
        MangaInfo? testManga = searchResult.FirstOrDefault(r => r.Identifier == "f9c33607-9180-4ba6-b85c-e4b5faee7192");
        Assert.NotNull(testManga);
        Assert.Equal("Official \"Test\" Manga", testManga.Title);
        Assert.False(string.IsNullOrEmpty(testManga.Description));
        Assert.Equal("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192", testManga.Url);
        Assert.True(testManga.Cover.Length > 0);
    }

    [Theory]
    [InlineData("en", "en")]
    [InlineData("de-DE", "de")]
    [InlineData("pt", "pt")]
    [InlineData("pt-BR", "pt-br")]
    [InlineData("es-419", "es-la")]
    [InlineData("zh-HK", "zh-hk")]
    public void LanguagesAreRequestedWithTheirMangaDexCode(string language, string expected) =>
        Assert.Equal(expected, MangaDex.ToMangaDexLanguage(new Language(language)));

    [Fact]
    public async Task CoverOfASeriesAddedByUrlIsDownloaded()
    {
        // https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga
        MangaInfo seriesInfo = new(
            _extension.Identifier,
            string.Empty,
            "https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192",
            "f9c33607-9180-4ba6-b85c-e4b5faee7192",
            new TrangaImage()
        );

        TrangaImage? cover = await _extension.GetCover(seriesInfo, ct);

        Assert.NotNull(cover);
        Assert.True(cover.Length > 0);
    }

    [Fact]
    public async Task CoverOfAnUnknownSeriesIsNull()
    {
        MangaInfo seriesInfo = new(_extension.Identifier, string.Empty, string.Empty, Guid.NewGuid().ToString(), new TrangaImage());

        Assert.Null(await _extension.GetCover(seriesInfo, ct));
    }

    [Fact]
    public async Task ChapterRetrievalReturnsChapters()
    {
        // https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga
        // https://mangadex.org/chapter/249f2aa4-38a9-428f-8632-9a4aecc013ad
        MangaInfo chapterInfo = new (
            _extension.Identifier,
            "Official \"Test\" Manga",
            "https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192",
            "f9c33607-9180-4ba6-b85c-e4b5faee7192",
            new TrangaImage()
        );
        List<ChapterInfo>? chapters = await _extension.GetChapters(chapterInfo, "en"!, ct);
        Assert.NotNull(chapters);
        Assert.NotEmpty(chapters);
        Assert.True(chapters.Count > 100); // multiple pages
        Assert.Contains("249f2aa4-38a9-428f-8632-9a4aecc013ad", chapters.Select(c => c.Identifier));
        ChapterInfo knownChapter = chapters.Single(c => c.Identifier == "249f2aa4-38a9-428f-8632-9a4aecc013ad");
        Assert.NotNull(knownChapter.ReleaseDate);
    }
    

    [Fact]
    public async Task ChapterImagesReturnsImage()
    {
        // https://mangadex.org/chapter/249f2aa4-38a9-428f-8632-9a4aecc013ad
        ChapterInfo mangaInfo = new (
            _extension.Identifier,
            string.Empty,
            "https://mangadex.org/chapter/249f2aa4-38a9-428f-8632-9a4aecc013ad",
            "249f2aa4-38a9-428f-8632-9a4aecc013ad"
        );
        List<ChapterImage>? images = await _extension.FetchChapterImages(mangaInfo, ct);
        Assert.NotNull(images);
        Assert.Single(images);
        Assert.Equal("249f2aa4-38a9-428f-8632-9a4aecc013ad", images.First().chapterIdentifier);
        Assert.Equal(0, images.First().order);
    }
    
    [Fact]
    public async Task DownloadSearchReturnsManga()
    {
        SearchQuery searchQuery = new()
        {
            Title = "Sousou no Frieren"
        };
        List<SearchResult>? result = await _extension.SearchMetadata(searchQuery, ct);
        Assert.NotNull(result);
        SearchResult? manga = result.FirstOrDefault(r => r.Url == "https://mangadex.org/title/b0b721ff-c388-4486-aa0f-c2b0bb321512");
        Assert.NotNull(manga);
        Assert.Equal("Sousou no Frieren", manga.Series);
    }

    [Fact]
    public async Task DownloadSearchWithSubLocaleMatchesLanguageOnlyEntry()
    {
        // MangaDex only has an "en" title, not "en-gb" - the sub-locale should still match it.
        SearchQuery searchQuery = new()
        {
            Title = "Sousou no Frieren",
            Language = "en-gb"
        };
        List<SearchResult>? result = await _extension.SearchMetadata(searchQuery, ct);
        Assert.NotNull(result);
        SearchResult? manga = result.FirstOrDefault(r => r.Url == "https://mangadex.org/title/b0b721ff-c388-4486-aa0f-c2b0bb321512");
        Assert.NotNull(manga);
        Assert.Equal("Sousou no Frieren", manga.Series);
    }

    [Fact]
    public async Task IdReturnsManga()
    {
        SearchQuery searchQuery = new()
        {
            MangaDexSeriesId = Guid.Parse("b0b721ff-c388-4486-aa0f-c2b0bb321512")
        };
        List<SearchResult>? result = await _extension.SearchMetadata(searchQuery, ct);
        Assert.NotNull(result);
        SearchResult? manga = result.FirstOrDefault(r => r.Url == "https://mangadex.org/title/b0b721ff-c388-4486-aa0f-c2b0bb321512");
        Assert.NotNull(manga);
    }

    [Fact]
    public void ParseIdentifierFromUrlReturnsIdentifierForMangaPage()
    {
        Assert.Equal("f9c33607-9180-4ba6-b85c-e4b5faee7192",
            _extension.ParseIdentifierFromUrl("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192"));
    }

    [Fact]
    public void ParseIdentifierFromUrlReturnsIdentifierWhenTrailingSlugPresent()
    {
        Assert.Equal("f9c33607-9180-4ba6-b85c-e4b5faee7192",
            _extension.ParseIdentifierFromUrl("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga"));
    }

    [Fact]
    public void ParseIdentifierFromUrlReturnsNullForForeignSite()
    {
        Assert.Null(_extension.ParseIdentifierFromUrl("https://asurascans.com/comics/solo-leveling-ragnarok"));
    }

    [Fact]
    public void ParseIdentifierFromUrlReturnsNullForNonGuidSegment()
    {
        Assert.Null(_extension.ParseIdentifierFromUrl("https://mangadex.org/title/not-a-guid"));
    }

    [Theory]
    [InlineData("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192")]
    [InlineData("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga")]
    [InlineData("https://www.mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/")]
    public void ParseSearchQueryFromUrlReturnsMangaDexId(string url)
    {
        SearchQuery? query = _extension.ParseSearchQueryFromUrl(url);
        Assert.NotNull(query);
        Assert.Equal(Guid.Parse("f9c33607-9180-4ba6-b85c-e4b5faee7192"), query.MangaDexSeriesId);
        Assert.Null(query.Title);
    }

    [Theory]
    [InlineData("https://comick.io/title/f9c33607-9180-4ba6-b85c-e4b5faee7192")]
    [InlineData("https://mangadex.org/group/f9c33607-9180-4ba6-b85c-e4b5faee7192")]
    [InlineData("https://mangadex.org/title/not-a-guid")]
    public void ParseSearchQueryFromUrlRejectsOtherUrls(string url) =>
        Assert.Null(_extension.ParseSearchQueryFromUrl(url));

    [Fact]
    public async Task MetadataSearchByUrlReturnsExactManga()
    {
        SearchQuery query = _extension.ParseSearchQueryFromUrl("https://mangadex.org/title/f9c33607-9180-4ba6-b85c-e4b5faee7192/official-test-manga")!;
        List<SearchResult>? result = await _extension.SearchMetadata(query, ct);
        Assert.NotNull(result);
        SearchResult manga = Assert.Single(result);
        Assert.Equal("f9c33607-9180-4ba6-b85c-e4b5faee7192", manga.Identifier);
    }

    [Fact]
    public async Task MetadataSearchByUnknownIdDoesNotFallBackToArbitraryResults()
    {
        // Without a title there is nothing to fall back on - an unknown id must not turn into a title-less search.
        List<SearchResult>? result = await _extension.SearchMetadata(new SearchQuery(MangaDexSeriesId: Guid.Empty), ct);
        Assert.True(result is null or { Count: 0 });
    }
}
