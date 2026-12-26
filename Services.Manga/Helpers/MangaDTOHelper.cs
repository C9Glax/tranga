using Services.Manga.Database;
using Services.Manga.Entities;

namespace Services.Manga.Helpers;

internal static class MangaDTOHelper
{
    public static Entities.Manga ToDTO(this DbMangaMetadataEntries source) => new()
    {
        MangaId = source.MangaId,
        Monitored = source.Manga.Monitored,
        DownloadLanguage = source.Manga.DownloadLanguage,
        MetadataEntry = source.Metadata.ToDTO() with
        {
            Chosen = source.Chosen
        }
    };
}