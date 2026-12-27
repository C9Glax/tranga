/**
 * Answers the frontend's `/api/...` calls from data.ts and keeps everything else off the network. A call without a mock
 * fails the test (see test.ts).
 */
import type { BrowserContext, Request } from '@playwright/test';
import type { ServicesMangaSelectorDownloaderDefinition, ServicesMangaStepTestResult } from '../app/api/tranga/types.gen';
import weebCentral from '../../Extensions/Custom/Examples/weebcentral.json' with { type: 'json' };
import { chapters, covers, downloadExtensions, downloadLinks, mangas, metadataExtensions, searchResults, tasks, workers } from './data';

const searchTest: ServicesMangaStepTestResult = {
    requestUrl: 'https://weebcentral.com/search/data?text=lantern&limit=32&offset=0&display_mode=Full%20Display',
    statusCode: 200,
    itemCount: 2,
    rows: ['Lantern Street Bakery', 'Harbour of Paper Lanterns'].map((title) => ({
        title,
        url: `https://weebcentral.com/series/${title.replaceAll(' ', '-')}`,
        cover: `https://example.com/covers/${title.replaceAll(' ', '-')}.webp`,
    })),
    warnings: [],
};

const gitInfo = { sha: '0123abcd'.repeat(5), commit: '0123abcd', branch: 'external-connectors', version: '1.5.7', isDirty: false };

export type MockApi = Awaited<ReturnType<typeof mockApi>>;

export async function mockApi(context: BrowserContext, origin: string) {
    const api = {
        /** Set to make the app ask for a password. */
        authEnabled: false,
        /** Every API call the app made. */
        requests: [] as Request[],
        unhandled: [] as string[],
        createdSources: [] as ServicesMangaSelectorDownloaderDefinition[],
    };

    // keyed by method and path, with every id in the path replaced by {id}
    const handlers: Record<string, (request: Request, pathId: string) => unknown> = {
        'GET /auth/status': () => ({ enabled: api.authEnabled, configured: true }),
        'POST /auth/login': () => ({ token: 'e2e-token' }),
        'GET /mangas/settings/behavior': () => ({
            allowNsfw: false,
            allowNsfwLocked: false,
            chapterNamingScheme: '?V(Vol. %V ) Ch. %C?T( - %T)',
            chapterNamingSchemeLocked: false,
            downloadLanguage: 'en',
        }),
        'GET /mangas': () => mangas,
        'GET /mangas/{id}': (_, mangaId) => mangas.find((m) => m.mangaId === mangaId),
        'GET /mangas/{id}/downloadLinks': (_, mangaId) => downloadLinks.filter((l) => l.mangaId === mangaId),
        'GET /mangas/{id}/chapters': (_, mangaId) => chapters.filter((c) => c.mangaId === mangaId),
        'GET /mangas/{id}/metadata/related': () => [],
        'POST /mangas/search/{id}/downloadLinks': () => [],
        'GET /mangas/metadata/{id}': (_, metadataId) => mangas.find((m) => m.metadataEntry!.metadataId === metadataId)?.metadataEntry,
        'GET /mangas/metadata/{id}/manga': (_, metadataId) => mangas.find((m) => m.metadataEntry!.metadataId === metadataId),
        'GET /mangas/metadata/{id}/manga/related': (_, metadataId) =>
            mangas.filter((m) => m.metadataEntry!.metadataId === metadataId).map((m) => m.mangaId),
        'GET /tasks/manga/{id}/downloads': () => [],
        'POST /mangas/search': () => searchResults,
        'GET /mangas/metadata/extensions': () => ({ extensions: metadataExtensions }),
        'GET /mangas/downloadLinks/extensions': () => ({
            extensions: [
                ...downloadExtensions,
                ...api.createdSources.map((s) => ({ downloadExtensionsId: s.id, name: s.name, iconUrl: '', isCustom: true })),
            ],
        }),
        'GET /mangas/customDownloaders': () => api.createdSources,
        'GET /mangas/customDownloaders/capabilities': () => ({ flareSolverrConfigured: true, allowPrivateHosts: false }),
        'GET /mangas/customDownloaders/examples': () => [weebCentral],
        'POST /mangas/customDownloaders/test': () => searchTest,
        'POST /mangas/customDownloaders': (request) => {
            const source = { ...request.postDataJSON(), id: '00000000-0000-4000-8000-000000000999' };
            api.createdSources.push(source);
            return source;
        },
        'GET /notifications/extensions': () => [],
        'GET /notifications/extensions/apprise/services': () => [
            {
                name: 'Gotify',
                setupUrl: 'https://appriseit.com/services/gotify/',
                schemas: ['gotifys', 'gotify'],
                templates: ['{schema}://{host}/{token}', '{schema}://{host}:{port}/{token}'],
                fields: [
                    { key: 'host', name: 'Hostname', secret: false, listDelimiter: null, choices: null, hint: null },
                    { key: 'port', name: 'Port', secret: false, listDelimiter: null, choices: null, hint: null },
                    { key: 'token', name: 'Token', secret: true, listDelimiter: null, choices: null, hint: null },
                ],
            },
        ],
        'GET /libraries': () => [],
        'GET /libraries/mappings/{id}': () => [],
        'GET /tasks': () => tasks,
        'GET /tasks/workers': () => workers,
        'GET /tasks/{id}': (_, taskId) => tasks.find((t) => t.taskId === taskId),
        'GET /tasks/{id}/logs': () => [],
        'GET /mangas/gitinfo': () => gitInfo,
        'GET /tasks/gitinfo': () => gitInfo,
        'GET /notifications/gitinfo': () => gitInfo,
        'GET /libraries/gitinfo': () => gitInfo,
        'GET /auth/gitinfo': () => gitInfo,
        'GET /mangas/dependencies': () => [
            { name: 'PostgreSQL', version: '18.3' },
            { name: 'RabbitMQ', version: null },
        ],
        'GET /notifications/dependencies': () => [{ name: 'Apprise', version: '1.9.5' }],
    };

    await context.route('**/*', async (route) => {
        const request = route.request();
        const url = new URL(request.url());
        if (url.origin !== origin) return route.abort();
        // Nuxt's own icon endpoint lives under /api too, it is part of the app
        if (!url.pathname.startsWith('/api/') || url.pathname.startsWith('/api/_nuxt_icon/')) return route.continue();

        api.requests.push(request);
        const path = url.pathname.slice('/api'.length);
        const pathId = path.match(/[0-9a-f]{8}-[0-9a-f-]{27}/)?.[0] ?? '';
        const key = `${request.method()} ${pathId ? path.replace(pathId, '{id}') : path}`;

        if (key === 'GET /mangas/files/{id}' && covers[pathId]) {
            return route.fulfill({ contentType: 'image/svg+xml', body: covers[pathId] });
        }
        const body = handlers[key]?.(request, pathId);
        if (body === undefined) {
            api.unhandled.push(`${request.method()} ${path}`);
            return route.fulfill({ status: 404 });
        }
        return route.fulfill({ json: body });
    });

    return api;
}
