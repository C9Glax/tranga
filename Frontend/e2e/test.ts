/** `test` with the mocked API and a fixed clock, and the helper that takes the README screenshots. */
import { test as base, expect, type Page } from '@playwright/test';
import { now } from './data';
import { mockApi, type MockApi } from './mockApi';

export { expect };

export const test = base.extend<{ api: MockApi }>({
    api: [
        async ({ context, page, baseURL }, use) => {
            const api = await mockApi(context, new URL(baseURL!).origin);
            await page.clock.setFixedTime(now);
            // the guided tour of a first visit would cover the pages
            await context.addInitScript(() => localStorage.setItem('tranga-tour-first-download-seen', 'true'));
            await use(api);
            expect(api.unhandled, 'API calls without a mock').toEqual([]);
        },
        { auto: true },
    ],
});

/** The pages are rendered by the server: what is clicked or typed before Vue has taken over gets lost. */
export const hydrated = (page: Page) =>
    page.waitForFunction(() => (window as { useNuxtApp?: () => { isHydrating?: boolean } }).useNuxtApp?.().isHydrating === false);

export async function visit(page: Page, path: string) {
    await page.goto(path);
    await hydrated(page);
}

/** The toasts on screen. (Their text is also in a screen reader announcement, which shows up earlier.) */
export const toasts = (page: Page) => page.getByRole('region', { name: /notifications/i }).getByRole('listitem');

/**
 * Compares the page with `../Screenshots/<name>.png` (`npm run screenshots` rewrites it when it differs). Assert that the
 * content is there first: this only waits for what is common to all pages. Toasts are closed, so a test that expects one
 * has to wait for it before calling this.
 */
export async function screenshot(page: Page, name: string) {
    // last first: closing one does not move those before it
    for (const toast of (await toasts(page).all()).reverse()) await toast.getByRole('button', { name: 'Close' }).click();
    await expect(toasts(page)).toHaveCount(0);
    // no hover effects, loading placeholders or half loaded images
    await page.mouse.move(0, 0);
    await expect(page.locator('.animate-pulse:visible')).toHaveCount(0);
    await page.waitForFunction(() => [...document.images].every((image) => image.complete));
    await expect(page).toHaveScreenshot(`${name}.png`);
}
