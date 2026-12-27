/**
 * What the mocked API answers. Everything is made up (titles, texts, cover art), it ends up in the README screenshots.
 * The types are the generated ones, so `npm run typecheck` fails when the API changes shape.
 */
import type {
    ServicesMangaDownloadExtension,
    ServicesMangaManga,
    ServicesMangaMangaChapter,
    ServicesMangaMangaDownloadLink,
    ServicesMangaMetadata,
    ServicesMangaMetadataExtension,
    ServicesTasksTask,
    ServicesTasksTaskState,
    ServicesTasksWorker,
} from '../app/api/tranga/types.gen';

const id = (n: number) => `00000000-0000-4000-8000-${String(n).padStart(12, '0')}`;

const svg = (width: number, height: number, content: string) =>
    `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}">${content}</svg>`;

/** A landscape in three colours with a moon, different enough per manga. */
const cover = (sky: string, horizon: string, land: string, moonX: number) =>
    svg(
        240,
        360,
        `<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${sky}"/><stop offset="1" stop-color="${horizon}"/></linearGradient></defs>` +
            `<rect width="240" height="360" fill="url(#g)"/>` +
            `<circle cx="${moonX}" cy="90" r="42" fill="#fff" opacity="0.85"/>` +
            `<path d="M0 250 L70 160 L130 240 L180 180 L240 260 V360 H0 Z" fill="${land}" opacity="0.7"/>` +
            `<path d="M0 300 L90 230 L160 300 L240 240 V360 H0 Z" fill="${land}"/>`,
    );

const icon = (color: string, letter: string) =>
    `data:image/svg+xml,${encodeURIComponent(
        svg(
            32,
            32,
            `<rect width="32" height="32" rx="7" fill="${color}"/><text x="16" y="23" font-family="sans-serif" font-size="20" font-weight="bold" text-anchor="middle" fill="#fff">${letter}</text>`,
        ),
    )}`;

export const metadataExtensions: ServicesMangaMetadataExtension[] = [
    { metadataExtensionId: id(1), name: 'MangaDex', iconUrl: icon('#f97316', 'D') },
    { metadataExtensionId: id(2), name: 'MangaUpdates', iconUrl: icon('#2563eb', 'U') },
];

export const downloadExtensions: ServicesMangaDownloadExtension[] = [
    { downloadExtensionsId: id(1), name: 'MangaDex', iconUrl: icon('#f97316', 'D'), isCustom: false },
    { downloadExtensionsId: id(3), name: 'MANGA Plus', iconUrl: icon('#dc2626', 'P'), isCustom: false },
];

/** Cover images by file id, served as `/mangas/files/{id}`. */
export const covers: Record<string, string> = {
    [id(101)]: cover('#1e1b4b', '#f5a9b8', '#312e81', 165),
    [id(102)]: cover('#042f2e', '#5bcefa', '#134e4a', 70),
    [id(103)]: cover('#431407', '#fdba74', '#7c2d12', 120),
    [id(104)]: cover('#3b0764', '#c4b5fd', '#581c87', 60),
};

const metadata = (n: number, series: string, summary: string): ServicesMangaMetadata => ({
    metadataId: id(200 + n),
    metadataExtensionId: id(1),
    identifier: `${series.toLowerCase().replaceAll(/[^a-z]+/g, '-')}`,
    series,
    summary,
    year: 2022,
    status: 'Ongoing',
    coverId: id(100 + n),
    url: 'https://example.com',
    nsfw: false,
});

export const mangas: ServicesMangaManga[] = [
    {
        mangaId: id(301),
        monitored: true,
        metadataEntry: metadata(
            1,
            'The Moonlit Cartographer',
            'Every night the coastline moves, and every morning Mira has to draw it again. When a map she has never seen ' +
                'turns up in her own handwriting, she sets out to find the island it shows before the tide takes it back.\n\n' +
                'A quiet adventure about ink, salt and the people who stay behind.',
        ),
    },
    {
        mangaId: id(302),
        monitored: true,
        metadataEntry: metadata(2, "The Tin Dragon's Apprentice", 'A clockmaker’s daughter repairs the last mechanical dragon.'),
    },
    {
        mangaId: id(303),
        monitored: false,
        metadataEntry: metadata(3, 'Harbour of Paper Lanterns', 'Letters to the drowned are answered, one lantern at a time.'),
    },
];

/** The one the manga page screenshots show. */
export const featured = mangas[0]!;

export const downloadLinks: ServicesMangaMangaDownloadLink[] = [
    {
        mangaId: featured.mangaId,
        matched: true,
        priority: 0,
        language: 'en',
        downloadId: id(401),
        downloadExtensionId: id(1),
        identifier: 'the-moonlit-cartographer',
        series: featured.metadataEntry!.series,
        summary: featured.metadataEntry!.summary,
        url: 'https://example.com',
        coverId: id(101),
        nsfw: false,
    },
];

const chapter = (n: number, number: string, title: string, daysAgo: number): ServicesMangaMangaChapter => ({
    mangaId: featured.mangaId,
    chapterId: id(700 + n),
    volume: '2',
    number,
    title,
    // relative to when the answer is sent, like the tasks' `lastRun`
    get releaseDate() {
        return new Date(Date.now() - daysAgo * 86_400_000).toISOString();
    },
    sourceUrl: 'https://example.com',
    isDownloaded: n === 0,
});

/** The last two are the ones the download tasks are about. */
export const chapters: ServicesMangaMangaChapter[] = [
    chapter(0, '11', 'Low Tide', 15),
    chapter(1, '12', 'The Shifting Shore', 8),
    chapter(2, '13', 'Salt on the Map', 1),
];

export const searchResults: ServicesMangaMetadata[] = [
    metadata(4, 'Lantern Street Bakery', 'The only bakery that opens at midnight has unusual regulars.'),
];

const periodicTask = (n: number, taskTypeName: string, minutesAgo: number, interval: string): ServicesTasksTask => ({
    taskId: id(500 + n),
    taskTypeId: id(600 + n),
    taskTypeName,
    taskType: 'PeriodicTask',
    // relative to when the answer is sent, so "5 minutes ago" stays that however long the run has been going
    get lastRun() {
        return new Date(Date.now() - minutesAgo * 60_000).toISOString();
    },
    status: 'Completed',
    interval,
});

const downloadTask = (n: number, number: string, status: ServicesTasksTaskState): ServicesTasksTask => ({
    taskId: id(510 + n),
    taskTypeId: id(610),
    taskTypeName: 'DownloadChapterTask',
    taskType: 'RunOnceTask',
    lastRun: null,
    status,
    manga: { mangaId: featured.mangaId, series: featured.metadataEntry!.series },
    chapter: { chapterId: id(700 + n), mangaId: featured.mangaId, volume: '2', number },
});

export const tasks: ServicesTasksTask[] = [
    downloadTask(1, '12', 'Running'),
    downloadTask(2, '13', 'Queued'),
    periodicTask(1, 'PeriodicMangaChapterFetcherTask', 5, '03:00:00'),
    periodicTask(2, 'MissingChapterScanTask', 2, '00:10:00'),
    periodicTask(3, 'DbFileCleanupTask', 20, '01:00:00'),
];

export const workers: ServicesTasksWorker[] = [
    {
        workerId: id(801),
        status: 'Busy',
        currentTaskId: tasks[0]!.taskId,
        currentTaskTypeId: tasks[0]!.taskTypeId,
        startedAt: '2026-01-01T00:00:00Z',
        lastHeartbeat: '2026-01-01T00:00:00Z',
    },
    { workerId: id(802), status: 'Idle', startedAt: '2026-01-01T00:00:00Z', lastHeartbeat: '2026-01-01T00:00:00Z' },
];
