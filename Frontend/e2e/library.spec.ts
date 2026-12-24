import type { Page } from '@playwright/test';
import { featured, mangas, searchResults } from './data';
import { expect, screenshot, test, visit } from './test';

const mangaUrl = `/manga/${featured.mangaId}`;

const expectMangaPage = async (page: Page) => {
    // the summary is a read-only editor (the download link card repeats it)
    await expect(page.getByRole('textbox').getByText('Every night the coastline moves')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Unmatch' })).toBeVisible();
    // the cover of the manga and the one of its download link
    await expect(page.locator('img[src^="blob:"]')).toHaveCount(2);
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
