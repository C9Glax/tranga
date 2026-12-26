import { featured } from './data';
import { expect, test, visit } from './test';

test('asks for the download language before looking for download links', async ({ page }) => {
    await page.route(`**/api/mangas/${featured.mangaId}/downloadLanguage`, (route) => route.fulfill({ json: {} }));
    // a new manga has no download links yet
    await page.route(`**/api/mangas/${featured.mangaId}/downloadLinks`, (route) => route.fulfill({ json: [] }));
    await visit(page, `/metadata/${featured.metadataEntry!.metadataId}`);
    // start at "Open the Manga page", the fourth step
    await page.evaluate(() =>
        (window as unknown as { useNuxtApp: () => { $tour: { tour: { start: (index: number) => void } } } })
            .useNuxtApp()
            .$tour.tour.start(3),
    );
    await page.locator('.tour-go-to-manga').click();

    const step = page.getByText('Choose the language');
    await expect(step).toBeVisible();
    // opening the select must not advance the tour
    await page.getByLabel('Download language').click();
    await expect(page.getByRole('option', { name: 'German', exact: true })).toBeVisible();
    await expect(step).toBeVisible();

    const request = page.waitForRequest((r) => r.method() === 'PATCH');
    await page.getByRole('option', { name: 'German', exact: true }).click();
    expect((await request).postDataJSON()).toEqual({ downloadLanguage: 'de' });
    await expect(page.getByText('Find download sources')).toBeVisible();
});

test('lets the tour keep the default download language', async ({ page }) => {
    await visit(page, `/manga/${featured.mangaId}`);
    await page.evaluate(() =>
        (window as unknown as { useNuxtApp: () => { $tour: { tour: { start: (index: number) => void } } } })
            .useNuxtApp()
            .$tour.tour.start(4),
    );

    await expect(page.getByText('Choose the language')).toBeVisible();
    await page.getByRole('button', { name: 'Next step' }).click();
    await expect(page.getByText('Find download sources')).toBeVisible();
});
