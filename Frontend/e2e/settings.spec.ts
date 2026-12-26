import type { Page } from '@playwright/test';
import { expect, screenshot, test, toasts, visit } from './test';

test('shows the behavior settings', async ({ page }) => {
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Behavior' }).click();
    await expect(page.getByRole('radio')).toHaveCount(3);
    await expect(page.getByLabel('Chapter naming scheme')).toBeEnabled();
    await screenshot(page, 'settings-behavior');
});

const behaviorSettings = {
    allowNsfw: false,
    allowNsfwLocked: false,
    chapterNamingScheme: 'Ch. %C',
    chapterNamingSchemeLocked: false,
    downloadLanguage: 'en',
};

test('links the versions of the services and their dependencies', async ({ page }) => {
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Debug' }).click();

    const row = (name: string) => page.getByRole('row').filter({ has: page.getByRole('cell', { name, exact: true }) });
    const link = (service: string, name: string) => row(service).getByRole('link', { name, exact: true });
    const repository = 'https://github.com/C9Glax/tranga';

    await expect(link('Manga', '1.5.7')).toHaveAttribute('href', `${repository}/pkgs/container/tranga-services_manga`);
    await expect(link('Manga', '0123abcd')).toHaveAttribute('href', `${repository}/commit/0123abcd`);
    await expect(link('Manga', 'external-connectors')).toHaveAttribute('href', `${repository}/tree/external-connectors`);
    await expect(link('PostgreSQL', '18.3')).toHaveAttribute('href', 'https://www.postgresql.org/docs/release/18.3/');
    await expect(link('Apprise', '1.9.5')).toHaveAttribute('href', 'https://github.com/caronc/apprise/releases/tag/v1.9.5');
    // a server that could not be asked has nothing to link to
    await expect(row('RabbitMQ')).toContainText('unknown');
    await expect(row('RabbitMQ').getByRole('link')).toHaveCount(0);
    // the frontend's own values are those of the checkout it was built from
    await expect(row('Frontend').getByRole('link')).toHaveCount(3);
});

test('sets the download language', async ({ page }) => {
    await page.route('**/api/mangas/settings/behavior', (route) => route.fulfill({ json: behaviorSettings }));
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Behavior' }).click();

    const request = page.waitForRequest((r) => r.method() === 'PATCH');
    await page.getByLabel('Download language').click();
    await page.getByRole('option', { name: 'German', exact: true }).click();
    expect((await request).postDataJSON()).toEqual({ downloadLanguage: 'de' });
});

test('saves the chapter naming scheme', async ({ page }) => {
    await page.route('**/api/mangas/settings/behavior', (route) => route.fulfill({ json: behaviorSettings }));
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Behavior' }).click();
    const input = page.getByLabel('Chapter naming scheme');
    await expect(input).toHaveValue('Ch. %C');
    await input.fill('%C - %T');

    const request = page.waitForRequest((r) => r.method() === 'PATCH');
    await page.getByRole('button', { name: 'Save' }).click();
    expect((await request).postDataJSON()).toEqual({ chapterNamingScheme: '%C - %T' });
    await expect(toasts(page).filter({ hasText: 'Naming scheme saved.' })).toBeVisible();
});

test('does not offer to change a chapter naming scheme set by the environment', async ({ page }) => {
    await page.route('**/api/mangas/settings/behavior', (route) =>
        route.fulfill({ json: { ...behaviorSettings, chapterNamingSchemeLocked: true } }),
    );
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Behavior' }).click();
    await expect(page.getByLabel('Chapter naming scheme')).toBeDisabled();
    await expect(page.getByRole('button', { name: 'Save' })).toBeDisabled();
});

/** Answers the request that adds a notification extension, the list of extensions stays with mockApi.ts. */
const answerAddExtension = (page: Page, response: { status?: number; json?: object }) =>
    page.route('**/api/notifications/extensions', (route) =>
        route.request().method() === 'PUT' ? route.fulfill(response) : route.fallback(),
    );

async function openExtensionForm(page: Page) {
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Notifications' }).click();
    await page.getByRole('button', { name: 'Add extension' }).click();
}

test('reports a notification extension that cannot be added', async ({ page }) => {
    // the server answers 400 when the test notification cannot be delivered
    await answerAddExtension(page, { status: 400 });
    await openExtensionForm(page);
    await page.getByLabel('Name', { exact: true }).fill('Unreachable');
    await page.getByLabel('Service Url').fill('ntfy://does-not-exist/topic');
    await page.getByRole('button', { name: 'Add', exact: true }).click();
    await expect(toasts(page).filter({ hasText: 'Failed adding extension!' })).toBeVisible();
});

test('adds a notification extension from the fields of a service', async ({ page }) => {
    await answerAddExtension(page, { json: {} });
    await openExtensionForm(page);
    const add = page.getByRole('button', { name: 'Add', exact: true });
    await page.getByLabel('Name', { exact: true }).fill('Phone');
    await page.getByLabel('Service', { exact: true }).click();
    await page.getByRole('option', { name: 'Gotify' }).click();
    await page.getByLabel('Hostname').fill('https://gotify.example.com/');
    await expect(page.getByText('Some values are still missing')).toBeVisible();
    await expect(add).toBeDisabled();
    await page.getByLabel('Token').fill('AbC123');

    const request = page.waitForRequest((r) => r.method() === 'PUT');
    await add.click();
    expect((await request).postDataJSON()).toMatchObject({ name: 'Phone', serviceUrl: 'gotifys://gotify.example.com/AbC123' });
    await expect(toasts(page).filter({ hasText: 'Added extension.' })).toBeVisible();
});

test('shows which section of the notification form is on screen', async ({ page }) => {
    // so low that the form does not fit, however it is scrolled
    await page.setViewportSize({ width: 1920, height: 300 });
    await openExtensionForm(page);
    await page.getByLabel('Service', { exact: true }).click();
    await page.getByRole('option', { name: 'Gotify' }).click();
    await page.getByLabel('Token').fill('AbC123');
    const section = (name: string) => page.getByRole('navigation').getByRole('link', { name, exact: true });
    const active = /(^|\s)text-primary(\s|$)/;

    await page.getByRole('heading', { name: 'Name' }).scrollIntoViewIfNeeded();
    await expect(section('Name')).toHaveClass(active);

    await section('Parameters').click();
    await expect(page.getByRole('heading', { name: 'Parameters' })).toBeInViewport();
    await expect(section('Parameters')).toHaveClass(active);
    await expect(section('Name')).not.toHaveClass(active);
    await expect(section('Service')).not.toHaveClass(active);
    // the link only scrolls, what was filled in stays
    await expect(page.getByLabel('Token')).toHaveValue('AbC123');

    // further down no heading is on screen, the section still is
    await page.getByRole('link', { name: 'How to get these values' }).scrollIntoViewIfNeeded();
    await expect(page.getByRole('heading', { name: 'Parameters' })).not.toBeInViewport();
    await expect(section('Parameters')).toHaveClass(active);
    await expect(section('Name')).not.toHaveClass(active);
});

test('adds a custom source from an example', async ({ page, api }) => {
    await visit(page, '/settings/sources');
    await expect(page.getByText('MANGA Plus')).toBeVisible();
    await screenshot(page, 'settings-sources');

    await page.getByRole('link', { name: 'Add custom source' }).click();
    await page.getByRole('button', { name: 'Start from an example' }).click();
    await page.getByRole('menuitem', { name: /weebcentral/i }).click();
    await expect(toasts(page).filter({ hasText: 'Loaded example' })).toHaveCount(1);
    await page.getByLabel('Name', { exact: true }).fill('WeebCentral');
    await screenshot(page, 'settings-sources-new');

    await page.getByRole('button', { name: 'Next', exact: true }).click();
    await page.getByPlaceholder('one piece').fill('lantern');
    await page.getByRole('button', { name: 'Test', exact: true }).click();
    await expect(page.getByText('2 items extracted')).toBeVisible();
    await screenshot(page, 'settings-sources-test');

    // series -> chapters -> pages, only the last step can create the source
    for (let step = 0; step < 3; step++) await page.getByRole('button', { name: 'Next', exact: true }).click();
    await page.getByRole('button', { name: 'Create source' }).click();

    await expect(page).toHaveURL('/settings/sources');
    await expect(page.getByText('WeebCentral', { exact: true })).toBeVisible();
    await expect(toasts(page).filter({ hasText: 'Created WeebCentral.' })).toBeVisible();
    expect(api.createdSources).toMatchObject([{ name: 'WeebCentral', baseUrl: 'https://weebcentral.com' }]);
    await screenshot(page, 'settings-sources-custom');
});
