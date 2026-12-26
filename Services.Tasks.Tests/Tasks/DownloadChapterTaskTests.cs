using Common.Datatypes;
using Common.Helpers;
using Common.Services.Events;
using Common.Settings;
using Common.Tests;
using Extensions;
using Extensions.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RabbitMQ.Client;
using Services.Manga.Database;
using Services.Tasks.Tasks;
using Services.Tasks.TaskTypes;
using Services.Tasks.Tests.Helpers;
using Services.Tasks.WorkerLogic;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Constants = Common.Settings.Constants;

namespace Services.Tasks.Tests.Tasks;

public class DownloadChapterTaskTests : TrangaTest
{
    [Fact]
    public async Task ExecuteAsync_NamesFileWithTheSchemeSavedInTheDatabase()
    {
        Assert.SkipWhen(Settings.ChapterNamingSchemeLocked, "ChapterNamingScheme is locked by the environment variable.");
        OnePageExtension extension = new();
        DownloadExtensionsCollection.RegisterProvider(new OnePageProvider(extension));
        await DownloadExtensionsCollection.RefreshAsync(ct);

        Mock<IChannel> channel = new();
        channel.SetupGet(c => c.IsOpen).Returns(true);
        IServiceProvider services = MangaContextFactory.CreateServices(s => s.AddSingleton(new EventPublisher(channel.Object)));

        using IServiceScope seedScope = services.CreateScope();
        MangaContext context = seedScope.ServiceProvider.GetRequiredService<MangaContext>();
        DbManga manga = new() { Monitored = true };
        DbMetadata metadata = new() { MetadataExtension = Guid.CreateVersion7(), Identifier = "id", Series = $"{Guid.NewGuid():N}" };
        context.Mangas.Add(manga);
        await context.SaveChangesAsync(ct);
        context.MangaMetadataEntries.Add(new DbMangaMetadataEntries
        {
            MangaId = manga.MangaId,
            MetadataId = metadata.MetadataId,
            Chosen = true,
            Manga = manga,
            Metadata = metadata
        });
        DbChapter chapter = new() { MangaId = manga.MangaId, Number = "1" };
        context.Chapters.Add(chapter);
        context.ChapterDownloadLinks.Add(new DbChapterDownloadLink
        {
            ChapterId = chapter.ChapterId,
            DownloadExtension = extension.Identifier,
            Identifier = "chapter",
            Priority = 0
        });
        context.Settings.Add(new DbSetting { Key = DbSetting.ChapterNamingSchemeKey, Value = "%C - saved" });
        await context.SaveChangesAsync(ct);

        string original = Settings.ChapterNamingScheme;
        string directory = Path.Join(Constants.MangaDirectory, metadata.Series);
        try
        {
            using IServiceScope scope = services.CreateScope();
            DownloadChapterTask task = new(manga.MangaId, chapter.ChapterId);
            await task.ExecuteAsync(scope, NoOpLogger.Instance, ct);

            Assert.Equal(TaskState.Completed, task.Status);
            Assert.Equal("1 - saved.cbz", (await context.Files.SingleAsync(ct)).Name);
            Assert.True(File.Exists(Path.Join(directory, "1 - saved.cbz")));
        }
        finally
        {
            Settings.ChapterNamingScheme = original;
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void DependsOnTaskTypeIds_ContainsGetMangaChaptersTask()
    {
        DownloadChapterTask task = new(Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.Contains(GetMangaChaptersTask.TaskTypeIdValue, task.DependsOnTaskTypeIds);
    }

    [Fact]
    public async Task ExecuteAsync_UnknownChapter_EndsFailed()
    {
        using IServiceScope scope = MangaContextFactory.CreateServices().CreateScope();
        DownloadChapterTask task = new(Guid.CreateVersion7(), Guid.CreateVersion7());

        await task.ExecuteAsync(scope, NoOpLogger.Instance, TestContext.Current.CancellationToken);

        Assert.Equal(TaskState.Failed, task.Status);
    }

    [Fact]
    public void IsBlocked_WhileGetMangaChaptersTaskForSameMangaIsNonTerminal_ThenUnblockedOnceCompleted()
    {
        Guid mangaId = Guid.CreateVersion7();
        GetMangaChaptersTask fetch = new(mangaId);
        DownloadChapterTask download = new(mangaId, Guid.CreateVersion7());

        try
        {
            TasksCollection.RunOnceTasks.TryAdd(fetch.TaskId, fetch);
            TasksCollection.RunOnceTasks.TryAdd(download.TaskId, download);

            Assert.True(TaskDependencyResolver.IsBlocked(download));

            fetch.Status = TaskState.Completed;

            Assert.False(TaskDependencyResolver.IsBlocked(download));
        }
        finally
        {
            TasksCollection.RunOnceTasks.TryRemove(fetch.TaskId, out _);
            TasksCollection.RunOnceTasks.TryRemove(download.TaskId, out _);
        }
    }

    /// <summary>A download extension without a website, every chapter has one page.</summary>
    private sealed class OnePageExtension : IDownloadExtension
    {
        public Guid Identifier { get; init; } = Guid.NewGuid();
        public string Name { get; init; } = "One Page";
        public string BaseUrl { get; init; } = "https://fake.test";
        public string IconUrl { get; init; } = "https://fake.test/icon.png";
        public Language[] SupportedLanguages { get; init; } = ["en"!];

        public Task<List<MangaInfo>?> SearchDownload(SearchQuery query, CancellationToken ct) => Task.FromResult<List<MangaInfo>?>([]);

        public string? ParseIdentifierFromUrl(string url) => null;

        public Task<List<ChapterInfo>?> GetChapters(MangaInfo mangaInfo, Language language, CancellationToken ct) => Task.FromResult<List<ChapterInfo>?>([]);

        public Task<List<ChapterImage>?> FetchChapterImages(ChapterInfo chapterInfo, CancellationToken ct)
        {
            using Image<Rgb24> image = new(4, 4);
            TrangaImage page = new();
            image.SaveAsJpeg(page);
            return Task.FromResult<List<ChapterImage>?>([new ChapterImage(Identifier, chapterInfo.Identifier, 0, page)]);
        }
    }

    private sealed class OnePageProvider(IDownloadExtension extension) : IDownloadExtensionProvider
    {
        public string Name => "One Page";

        public Task<IReadOnlyList<IDownloadExtension>> LoadAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<IDownloadExtension>>([extension]);
    }
}
