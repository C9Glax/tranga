using System.Threading.RateLimiting;
using Common.Datatypes;
using Common.Helpers;
using Common.Settings;
using Extensions.Data;
using Extensions.Helpers;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using GeneratedExtensionClients.GeneratedClients.MangaDex;
using Manga = GeneratedExtensionClients.GeneratedClients.MangaDex.Manga;

namespace Extensions.Extensions;

public sealed class MangaDex : IDownloadExtension, IMetadataExtension
{
    public Guid Identifier { get; init; } = Guid.Parse("019ce521-deaf-7739-9e14-eb6f4afc86e2");

    public string Name { get; init; } = "MangaDex";

    public Language[] SupportedLanguages { get; init; } = ["en"!];

    // ReSharper disable once ValueParameterNotUsed
    public string BaseUrl
    {
        get => Client.BaseUrl;
        init => Client.BaseUrl = "https://api.mangadex.org/";
    }

    public string IconUrl { get; init; } = "https://mangadex.org/img/brand/mangadex-logo.svg";

    private static readonly RequestClient MangaDexRequestClient = new(new SlidingWindowRateLimiter(
        new SlidingWindowRateLimiterOptions()
        {
            AutoReplenishment = true,
            Window = TimeSpan.FromSeconds(1),
            SegmentsPerWindow = 1,
            PermitLimit = 5,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        }));

    // ReSharper disable once InconsistentNaming
    private readonly MangaDexApiClient Client = new(MangaDexRequestClient);

    #region Search

    public async Task<List<MangaInfo>?> SearchDownload(SearchQuery query, CancellationToken ct)
    {
        if (await GetManga(query, ct) is not { } mangas)
            return null;

        List<Task<MangaInfo?>> tasks = mangas.Select(manga => ParseMangaInfo(manga, query.Language, ct)).ToList();
        await Task.WhenAll(tasks);

        List<MangaInfo> results = [];
        foreach (Task<MangaInfo?> task in tasks)
        {
            if (task is { IsCompletedSuccessfully: true, Result: { } parsed } &&
                (Settings.AllowNSFW || parsed.NSFW != true))
                results.Add(parsed);
        }

        return results;
    }

    private async Task<MangaInfo?> ParseMangaInfo(Manga manga, Language? language, CancellationToken ct)
    {
        if (manga.Id is not { } id)
            return null;
        if (GetLocalizedString(manga.Attributes?.Title, language) is not { } title)
            return null;
        if (await GetCover(manga, ct) is not { } cover)
            return null;
        string url = $"https://mangadex.org/title/{id}";
        return new MangaInfo(this.Identifier, title, url, id.ToString(), cover,
            GetLocalizedString(manga.Attributes?.Description, language),
            manga.Attributes?.ContentRating is { } rating && rating != MangaAttributesContentRating.Safe);
    }

    #endregion

    #region Identifier

    public string? ParseIdentifierFromUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Segments.Length < 3)
            return null;
        if (!uri.Segments[1].Equals("title/", StringComparison.OrdinalIgnoreCase))
            return null;
        string identifier = uri.Segments[2].Trim('/');
        return Guid.TryParse(identifier, out _) ? identifier : null;
    }

    /// <summary>The cover of the series with the id <see cref="MangaInfo.Identifier"/>, for a link added by its URL.</summary>
    public async Task<TrangaImage?> GetCover(MangaInfo mangaInfo, CancellationToken ct)
    {
        if (!Guid.TryParse(mangaInfo.Identifier, out Guid seriesId) ||
            await GetManga(new SearchQuery(MangaDexSeriesId: seriesId), ct) is not [{ } manga, ..])
            return null;

        return await GetCover(manga, ct);
    }

    public SearchQuery? ParseSearchQueryFromUrl(string url) =>
        UriHelper.GetPathSegmentsOnHost(url, "mangadex.org") is ["title", { } id, ..] && Guid.TryParse(id, out Guid seriesId)
            ? new SearchQuery(MangaDexSeriesId: seriesId)
            : null;

    #endregion

    #region Chapters

    private static readonly Anonymous9[] AllContentRatings =
        [Anonymous9.Safe, Anonymous9.Suggestive, Anonymous9.Erotica, Anonymous9.Pornographic];

    /// <summary>
    /// MangaDex's code for a language. It only keeps the region for a few of them, and has its own for Latin American
    /// Spanish.
    /// </summary>
    internal static string ToMangaDexLanguage(Language language) => language.Name switch
    {
        "es-419" => "es-la",
        "pt-BR" => "pt-br",
        "zh-HK" => "zh-hk",
        _ => language.TwoLetterISOLanguageName
    };

    public async Task<List<ChapterInfo>?> GetChapters(MangaInfo mangaInfo, Language language, CancellationToken ct)
    {
        int offset = 0;
        int total = 0;
        const int limit = 100;
        List<Chapter> chapters = [];
        do
        {
            ChapterList list = await Client.GetChapterAsync(
                manga: Guid.Parse(mangaInfo.Identifier),
                offset: offset,
                limit: limit,
                // https://api.mangadex.org/docs/3-enumerations/#language-codes--localization
                translatedLanguage: [ToMangaDexLanguage(language)],
                // The API excludes "pornographic" chapters unless asked for explicitly. The manga itself was already
                // chosen (and NSFW-filtered when searching), so every chapter of it has to be listed.
                contentRating: AllContentRatings,
                cancellationToken: ct);

            if (list.Data is null)
            {
                ExtensionLog.Logger.LogWarning("MangaDex returned no chapter list for series {Identifier} (offset {Offset}).",
                    mangaInfo.Identifier, offset);
                return null;
            }

            chapters.AddRange(list.Data);

            total = list.Total ?? 0;
            offset += limit;
        } while (offset < total);


        return ParseChaptersResult(chapters.ToArray());
    }

    private List<ChapterInfo> ParseChaptersResult(Chapter[] chapters)
    {
        List<ChapterInfo> result = new();
        foreach (Chapter chapter in chapters)
        {
            if (chapter.Attributes?.ExternalUrl is not null)
                continue; // Skip chapters from external providers
            if (chapter.Id is not { } id)
                continue;
            if (chapter.Attributes?.Chapter is not { } number)
                continue;
            string url = $"https://mangadex.org/chapter/{id}";
            DateTimeOffset? releaseDate = DateTimeOffset.TryParse(chapter.Attributes?.PublishAt, out DateTimeOffset parsed)
                ? parsed
                : null;
            result.Add(new ChapterInfo(this.Identifier, number, url, id.ToString(), chapter.Attributes?.Volume,
                chapter.Attributes?.Title, releaseDate));
        }

        return result;
    }

    #endregion

    #region Images

    public async Task<List<ChapterImage>?> FetchChapterImages(ChapterInfo chapterInfo, CancellationToken ct)
    {
        Response11 r = await Client.GetAtHomeServerChapterIdAsync(Guid.Parse(chapterInfo.Identifier),
            cancellationToken: ct);
        if (r.Chapter?.Data is null)
        {
            ExtensionLog.Logger.LogWarning("MangaDex returned no pages for chapter {Identifier}.", chapterInfo.Identifier);
            return null;
        }
        List<string> urls = r.Chapter.Data.Select(image => $"{r.BaseUrl}/data/{r.Chapter.Hash}/{image}").ToList();

        TrangaImage?[] downloaded = await Task.WhenAll(urls.Select(url => DownloadImage(url, ct)));

        // A chapter with a missing page is worse than no chapter, so any failed page fails the whole chapter.
        if (downloaded.Any(image => image is null))
            return null;

        return downloaded
            .Select((image, index) => new ChapterImage(this.Identifier, chapterInfo.Identifier, index, image!))
            .ToList();
    }

    /// <summary>Downloads one page, with retries. Returns null when all attempts fail.</summary>
    private static Task<TrangaImage?> DownloadImage(string url, CancellationToken ct) =>
        ImageDownloader.DownloadAsync(MangaDexRequestClient, () => new HttpRequestMessage(HttpMethod.Get, url), null, ct);

    #endregion

    #region SearchMetadata

    public async Task<List<SearchResult>?> SearchMetadata(SearchQuery searchQuery, CancellationToken ct)
    {
        if (await GetManga(searchQuery, ct) is not { } mangas)
            return null;

        List<Task<SearchResult?>> tasks = mangas.Select(m => ParseSearchResult(m, searchQuery.Language, ct)).ToList();
        await Task.WhenAll(tasks);

        List<SearchResult> results = [];
        foreach (Task<SearchResult?> task in tasks)
        {
            if (task is { IsCompletedSuccessfully: true, Result: { } parsed } &&
                (Settings.AllowNSFW || parsed.NSFW != true))
                results.Add(parsed);
        }

        return results;
    }


    private async Task<SearchResult?> ParseSearchResult(Manga manga, Language? language, CancellationToken ct)
    {
        if (manga.Id is not { } id)
            return null;
        if (GetLocalizedString(manga.Attributes?.Title, language) is not { } seriesTitle)
            return null;
        if (await GetCover(manga, ct) is not { } cover)
            return null;
        string url = $"https://mangadex.org/title/{id}";
        ReleaseStatus? status = manga.Attributes?.Status switch
        {
            MangaAttributesStatus.Completed => ReleaseStatus.Complete,
            MangaAttributesStatus.Ongoing => ReleaseStatus.Ongoing,
            MangaAttributesStatus.Cancelled => ReleaseStatus.Cancelled,
            MangaAttributesStatus.Hiatus => ReleaseStatus.Hiatus,
            _ => null
        };
        string[]? authors = manga.Relationships?.Where(r => r is { Type: "author", Attributes: AuthorAttributes })
            .Select(r =>
            {
                AuthorAttributes? a = r.Attributes as AuthorAttributes;
                return a?.Name!;
            }).ToArray();
        return new SearchResult()
        {
            MetadataExtensionIdentifier = this.Identifier,
            Identifier = id.ToString(),
            Series = seriesTitle,
            Summary = GetLocalizedString(manga.Attributes?.Description, language),
            Cover = cover,
            Year = manga.Attributes?.Year,
            Url = url,
            Status = status,
            Language = manga.Attributes?.OriginalLanguage,
            Genres = manga.Attributes?.Tags?.Select(t => GetLocalizedString(t.Attributes?.Name, language))
                .Where(t => t is not null).Select(t => t!).ToArray(),
            Authors = authors,
            NSFW = manga.Attributes?.ContentRating is { } rating && rating != MangaAttributesContentRating.Safe
        };
    }

    #endregion

    private async Task<Manga[]?> GetManga(SearchQuery searchQuery, CancellationToken ct)
    {
        Anonymous4[] includes =
        [
            Anonymous4.Manga,
            Anonymous4.Cover_art,
            Anonymous4.Author,
            Anonymous4.Artist,
            Anonymous4.Tag
        ];
        if (searchQuery.MangaDexSeriesId is { } seriesId)
        {
            try
            {
                if (await Client.GetMangaIdAsync(seriesId, includes, ct) is { Result: MangaResponseResult.Ok, Data: { } manga })
                    return [manga];
            }
            catch (MangaDexApiException)
            {
                // Unknown/removed id - handled below.
            }

            // Without a title there is nothing to fall back on: a title-less search would return arbitrary manga
            // rather than the one the id (e.g. from a pasted URL) refers to.
            if (string.IsNullOrWhiteSpace(searchQuery.Title))
                return null;
        }

        if (await Client.GetSearchMangaAsync(limit: 10, offset: 0, title: searchQuery.Title, includes: includes,
                cancellationToken: ct) is not { Result: "ok", Data: { } mangas })
            return null;

        return mangas.ToArray();
    }

    private async Task<TrangaImage?> GetCover(Manga manga, CancellationToken ct)
    {
        if (manga.Id is not { } id)
            return null;
        if (manga.Relationships?.FirstOrDefault(r => r.Type == "cover_art") is not { Attributes: JObject attributes } ||
            attributes.ToObject<CoverAttributes>() is not { } coverAttributes)
            return null;
        if (coverAttributes.FileName is not { } fileName)
            return null;
        Uri requestUri = new($"https://uploads.mangadex.org/covers/{id}/{fileName}");
        if (await MangaDexRequestClient.GetAsync(requestUri, ct) is not { IsSuccessStatusCode: true } response)
            return null;
        TrangaImage image = new();
        Stream data = await response.Content.ReadAsStreamAsync(ct);
        await data.CopyToAsync(image, ct);
        return image;
    }


    private string? GetLocalizedString(LocalizedString? str, Language? language)
    {
        if (str is null)
            return null;
        if (language is not null)
        {
            if (str.TryGetValue(language.Name, out string? exact))
                return exact;
            if (str.FirstOrDefault(kv => language.Equals(kv.Key)) is { Value: { } localeMatch })
                return localeMatch;
        }
        return str.FirstOrDefault().Value;
    }
}