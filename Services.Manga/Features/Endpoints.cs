using Common.Services;
using Services.Manga.Features.Chapters;
using Services.Manga.Features.CustomDownloaders;
using Services.Manga.Features.Dependencies;
using Services.Manga.Features.DownloadLinks;
using Services.Manga.Features.File;
using Services.Manga.Features.Manga;
using Services.Manga.Features.Manga.Search;
using Services.Manga.Features.Metadata;
using Services.Manga.Features.Settings;

namespace Services.Manga.Features;

internal sealed class Endpoints : EndpointsBuilder
{
    protected override void AddEndpoints(RouteGroupBuilder builder)
    {
        builder.MapGroup(string.Empty)
            .WithTags("Manga")
            .MapMangaEndpoints();
        
        builder.MapGroup("/chapters")
            .WithTags("Manga", "Chapter")
            .MapChapterEndpoints();
        
        builder.MapGroup("/metadata")
            .WithTags("Manga", "Metadata")
            .MapMetadataEndpoints();
        
        builder.MapGroup("/downloadLinks")
            .WithTags("Manga", "Download")
            .MapDownloadEndpoints();
        
        builder.MapGroup("/files")
            .WithTags("Manga", "Files")
            .MapFileEndpoints();

        builder.MapGroup("/settings")
            .WithTags("Manga", "Settings")
            .MapSettingsEndpoints();

        builder.MapGroup("/customDownloaders")
            .WithTags("Manga", "Download", "CustomDownloaders")
            .MapCustomDownloaderEndpoints();

        builder.MapGroup("/dependencies")
            .WithTags("Dependencies")
            .MapGet(string.Empty, GetDependenciesEndpoint.Handle)
            .WithSummary("Versions of the database and the message broker");
    }
}

internal static class EndpointHelpers
{
    internal static void MapMangaEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet(string.Empty, GetMangaListEndpoint.Handle)
            .WithSummary("List of all Manga");

        builder.MapGet("{mangaId}", GetMangaEndpoint.Handle)
            .WithSummary("Get Manga");

        builder.MapGet("{mangaId}/cover", GetMangaCoverEndpoint.Handle)
            .WithSummary("Cover of Manga");
        
        builder.MapGroup("/search").WithTags("Search").MapMangaSearchEndpoints();
        
        builder.MapGet("{mangaId}/metadata", GetMangaMetadataEndpoint.Handle)
            .WithSummary("Metadata of Manga")
            .WithTags("Metadata");
        
        builder.MapGet("{mangaId}/metadata/related", GetMangaMetadataEntriesEndpoint.Handle)
            .WithSummary("Metadata-Entries related to Manga")
            .WithTags("Metadata");

        builder.MapPatch("{mangaId}/metadata/{metadataId}", PatchMangaMetadataEntryChosenEndpoint.Handle)
            .WithSummary("Sets a Metadata-Entry as chosen \"Source of Truth\" for Manga")
            .WithTags("Metadata");

        builder.MapPatch("{mangaId}/monitored", PatchMangaMonitoredEndpoint.Handle)
            .WithSummary("Set the monitored status of a Manga");

        builder.MapPatch("{mangaId}/downloadLanguage", PatchMangaDownloadLanguageEndpoint.Handle)
            .ProducesValidationProblem()
            .WithSummary("Set the download language of a Manga");

        builder.MapPost("{mangaId}/sync",PostMangaSyncEndpoint.Handle)
            .WithSummary("Manually trigger a metadata sync to any linked library extensions (e.g. Komga)");

        builder.MapPost("{mangaId}/remove", PostMangaRemoveEndpoint.Handle)
            .WithSummary("Stop monitoring and un-choose a Manga, removing it from the Manga list");

        builder.MapPost("{mangaId}/merge", PostMangaMergeEndpoint.Handle)
            .WithSummary("Merge another Manga into this one, keeping this Manga's ID");

        builder.MapGet("{mangaId}/chapters", GetMangaChaptersEndpoint.Handle)
            .WithSummary("Chapters of Manga")
            .WithTags("Chapter");

        builder.MapGet("{mangaId}/downloadLinks", GetMangaDownloadLinksEndpoint.Handle)
            .WithSummary("Download-Links of Manga")
            .WithTags("Download");

        builder.MapPost("{mangaId}/downloadLinks", PostMangaDownloadLinkEndpoint.Handle)
            .WithSummary("Manually add a Download-Link for Manga by pasting its page URL on an extension's site")
            .WithTags("Download");

        builder.MapPatch("{mangaId}/downloadLinks/{downloadId}", PatchMangaDownloadLinkEndpoint.Handle)
            .WithSummary("Set Priority for Download-Link")
            .WithTags("Download");
    }

    internal static void MapChapterEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet(string.Empty, GetChaptersEndpoint.Handle)
            .WithSummary("Get Chapters");

        builder.MapGet("{chapterId}", GetChapterEndpoint.Handle)
            .WithSummary("Get Chapter");

        builder.MapDelete("{chapterId}", DeleteChapterEndpoint.Handle)
            .WithSummary("Delete Chapter");
    }

    private static void MapMangaSearchEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapPost(string.Empty, PostSearchMangaEndpoint.Handle)
            .WithSummary("Search Manga on Metadata-Extensions")
            .WithTags("Metadata");
        
        builder.MapPost("{mangaId}/downloadLinks", PostSearchMangaDownloadLinksEndpoint.Handle)
            .WithSummary("Search Manga on Download-Extensions")
            .WithTags("Download");
    }

    internal static void MapMetadataEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet("/extensions", GetMetadataExtensionsEndpoint.Handle)
            .WithSummary("Get Metadata-Extensions");

        builder.MapGet(string.Empty, GetMetadataEntriesEndpoint.Handle)
            .WithSummary("List of all Metadata-Entries");

        builder.MapGet("{metadataId}", GetMetadataEntryEndpoint.Handle)
            .WithSummary("Get Metadata-Entry");

        builder.MapGet("{metadataId}/manga", GetMetadataMangaEndpoint.Handle)
            .WithSummary("Mangas the Metadata-Entry is linked to")
            .WithTags("Manga");
        
        builder.MapGet("{metadataId}/manga/related", GetMetadataRelatedMangaIdsEndpoint.Handle)
            .WithSummary("IDs of Manga the Metadata-Entry is related to")
            .WithTags("Manga");
    }

    internal static void MapDownloadEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet("/extensions", GetDownloadExtensionsEndpoint.Handle)
            .WithSummary("Get Download-Extensions");

        builder.MapGet(string.Empty, GetDownloadLinksEndpoint.Handle)
            .WithSummary("List of all Download-Links");

        builder.MapGet("{downloadId}", GetDownloadLinkEndpoint.Handle)
            .WithSummary("Get Download-Link");
    }

    internal static void MapFileEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet("{fileId}", GetFileEndpoint.Handle)
            .WithSummary("Get File");
    }

    internal static void MapCustomDownloaderEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet(string.Empty, GetCustomDownloadersEndpoint.Handle)
            .WithSummary("List of all custom Download-Sources");

        builder.MapGet("capabilities", GetCustomDownloaderCapabilitiesEndpoint.Handle)
            .WithSummary("What this installation supports for custom Download-Sources");

        builder.MapGet("examples", GetCustomDownloaderExamplesEndpoint.Handle)
            .WithSummary("Example definitions of custom Download-Sources to start from");

        builder.MapGet("{customDownloaderId}", GetCustomDownloaderEndpoint.Handle)
            .WithSummary("Get custom Download-Source");

        // The 400 of these three is the request body failing its own validation (SelectorDownloaderSettings and the other
        // datatypes validate themselves, see Service.cs): it is only declared here so that the API documents it.
        builder.MapPost(string.Empty, PostCustomDownloaderEndpoint.Handle)
            .ProducesValidationProblem()
            .WithSummary("Create custom Download-Source");

        builder.MapPut("{customDownloaderId}", PutCustomDownloaderEndpoint.Handle)
            .ProducesValidationProblem()
            .WithSummary("Change custom Download-Source");

        builder.MapDelete("{customDownloaderId}", DeleteCustomDownloaderEndpoint.Handle)
            .WithSummary("Delete custom Download-Source");

        builder.MapPost("test", PostCustomDownloaderTestEndpoint.Handle)
            .ProducesValidationProblem()
            .WithSummary("Test one step of a custom Download-Source definition against the real website");
    }

    internal static void MapSettingsEndpoints(this RouteGroupBuilder builder)
    {
        builder.MapGet("behavior", GetBehaviorSettingsEndpoint.Handle)
            .WithSummary("Get the Behavior-Settings");

        builder.MapPatch("behavior", PatchBehaviorSettingsEndpoint.Handle)
            .WithSummary("Update the Behavior-Settings");
    }
}
