import type { Page } from '@playwright/test';
import type { ServicesMangaMetadata } from '../app/api/tranga/types.gen';
import { chapters, downloadLinks, featured, mangas, searchResults, tasks } from './data';
import { expect, screenshot, test, toasts, visit } from './test';

const mangaUrl = `/manga/${featured.mangaId}`;

const expectMangaSidebar = async (page: Page) => {
    const sidebar = page.getByRole('navigation');
    for (const name of ['Manga', 'Metadata-Entries', 'Manga Tasks', 'Manga Downloads', 'View in Library']) {
        await expect(sidebar.getByRole('link', { name, exact: true })).toBeVisible();
    }
    // they are on the manga page itself
    await expect(sidebar.getByRole('link', { name: 'Chapters' })).toHaveCount(0);
    await expect(sidebar.getByRole('link', { name: 'More Download-Links' })).toBeVisible();
    await expect(sidebar.getByRole('link', { name: 'Merge into…' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Sync to Library' })).toBeVisible();
    await expect(sidebar.getByRole('button', { name: 'Remove' })).toBeVisible();
};

test('keeps the manga sidebar on every page about the manga', async ({ page }) => {
    await page.route(`**/api/libraries/mappings/${featured.mangaId}`, (route) =>
        route.fulfill({ json: [{ seriesUrl: 'https://example.com/series' }] }),
    );
    const sidebar = page.getByRole('navigation');

    await visit(page, mangaUrl);
    await expectMangaSidebar(page);

    for (const [name, url] of [
        ['Metadata-Entries', `${mangaUrl}/metadataEntries`],
        ['Manga Tasks', `/tasks?manga=${featured.mangaId}`],
        ['Manga Downloads', `${mangaUrl}/downloads`],
        ['More Download-Links', `${mangaUrl}/downloadLinks`],
        ['Merge into…', `${mangaUrl}/merge`],
    ] as const) {
        await sidebar.getByRole('link', { name, exact: true }).click();
        await expect(page).toHaveURL(url);
        await expectMangaSidebar(page);
    }

    // these URLs do not name the manga
    await visit(page, `/metadata/${featured.metadataEntry!.metadataId}`);
    await expectMangaSidebar(page);
    await visit(page, `/tasks/${tasks[0]!.taskId}`);
    await expectMangaSidebar(page);

    await sidebar.getByRole('link', { name: 'All Tasks' }).click();
    await expect(page).toHaveURL('/tasks');
    await expect(sidebar.getByRole('link', { name: 'Manga Tasks' })).toHaveCount(0);
});

const expectMangaPage = async (page: Page) => {
    // the summary is a read-only editor (the download link card repeats it)
    await expect(page.getByRole('textbox').getByText('Every night the coastline moves')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Unmatch' })).toBeVisible();
    // the cover of the manga and the one of its download link
    await expect(page.locator('img[src^="blob:"]')).toHaveCount(2);
    for (const { title } of chapters) await expect(page.getByRole('cell', { name: title! })).toBeVisible();
};

test('lists the library and opens a manga', async ({ page }) => {
    await visit(page, '/');
    for (const manga of mangas) await expect(page.getByText(manga.metadataEntry!.series)).toBeVisible();
    await expect(page.locator('img[src^="blob:"]')).toHaveCount(mangas.length);
    await screenshot(page, 'startpage');

    // the link itself has no size, its child covers the card
    await page.locator(`a[href="${mangaUrl}"] > *`).click();
    await expect(page).toHaveURL(mangaUrl);
    await expectMangaPage(page);
    await screenshot(page, 'manga');
});

test.describe('light mode', () => {
    test.use({ colorScheme: 'light' });

    test('shows a manga', async ({ page }) => {
        await visit(page, mangaUrl);
        await expectMangaPage(page);
        await screenshot(page, 'manga-light');
    });
});

test('lists the download links in a carousel above the chapters', async ({ page }) => {
    const links = [1, 2, 3, 4].map((n) => ({ ...downloadLinks[0]!, downloadId: `${downloadLinks[0]!.downloadId.slice(0, -1)}${n}` }));
    await page.route(`**/api/mangas/${featured.mangaId}/downloadLinks`, (route) => route.fulfill({ json: links }));
    await visit(page, mangaUrl);

    const carousel = page.getByRole('region').filter({ has: page.getByRole('button', { name: 'Unmatch' }) });
    const previous = carousel.getByRole('button', { name: 'Prev' });
    await expect(carousel.getByRole('group').filter({ has: page.getByRole('button', { name: 'Unmatch' }) })).toHaveCount(links.length);
    expect((await carousel.boundingBox())!.y).toBeLessThan((await page.getByRole('table').boundingBox())!.y);
    await expect(previous).toBeDisabled();

    // in the priority input the arrow keys move the cursor, not the carousel
    await carousel.getByRole('spinbutton').first().press('ArrowRight');
    await expect(previous).toBeDisabled();

    await carousel.getByRole('button', { name: 'Next' }).click();
    await expect(previous).toBeEnabled();
});

test('deletes a chapter from the manga page', async ({ page }) => {
    await page.route(`**/api/mangas/chapters/${chapters[0]!.chapterId}`, (route) => route.fulfill({ json: {} }));
    await visit(page, mangaUrl);

    await page.getByRole('row', { name: chapters[0]!.title! }).getByRole('button', { name: 'Delete Chapter' }).click();
    const request = page.waitForRequest((r) => r.method() === 'DELETE');
    await page.getByRole('dialog').getByRole('button', { name: 'Delete', exact: true }).click();
    await request;
    await expect(toasts(page).filter({ hasText: 'Chapter deleted' })).toBeVisible();
});

test('overrides the download language of a manga', async ({ page }) => {
    await page.route(`**/api/mangas/${featured.mangaId}/downloadLanguage`, (route) => route.fulfill({ json: {} }));
    await visit(page, mangaUrl);

    const request = page.waitForRequest((r) => r.method() === 'PATCH');
    await page.getByLabel('Download language').click();
    await page.getByRole('option', { name: 'German', exact: true }).click();
    expect((await request).postDataJSON()).toEqual({ downloadLanguage: 'de' });
    await expect(toasts(page).filter({ hasText: 'Download language changed' })).toBeVisible();
});

test('can scroll to "Use as Source" below a long title and description', async ({ page }) => {
    const metadata: ServicesMangaMetadata = featured.metadataEntry!;
    const url: string = `**/api/mangas/metadata/${metadata.metadataId}`;
    const long: Partial<ServicesMangaMetadata> = {
        series: 'A very long title '.repeat(30),
        summary: 'A very long summary.\n\n'.repeat(100),
    };
    await page.route(url, (route) => route.fulfill({ json: { ...metadata, ...long } }));
    // not the source of the manga yet, so the page offers to make it one
    await page.route(`${url}/manga`, (route) => route.fulfill({ status: 404 }));
    await visit(page, `/metadata/${metadata.metadataId}`);
    await expect(page.getByText('A very long summary.').first()).toBeVisible();

    // scroll like a user does: scrollIntoView would also move what is clipped and cannot be scrolled
    const { width, height }: { width: number; height: number } = page.viewportSize()!;
    await page.mouse.move(width / 2, height / 2);
    await page.mouse.wheel(0, 100_000);
    await expect(page.getByRole('button', { name: 'Use as Source for Manga' })).toBeInViewport();
});

test('searches the metadata sources', async ({ page, api }) => {
    await visit(page, '/');
    await page
        .getByRole('button', { name: /search/i })
        .first()
        .click();
    await page.getByPlaceholder(/search for a title/i).fill('lantern');

    await expect(page.getByRole('dialog').getByText(searchResults[0]!.series)).toBeVisible();
    const search = api.requests.find((request) => request.url().endsWith('/api/mangas/search'));
    expect(search?.postDataJSON()).toMatchObject({ searchQuery: { title: 'lantern' } });
});
