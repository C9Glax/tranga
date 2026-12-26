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

test('reports a notification extension that cannot be added', async ({ page }) => {
    // the server answers 400 when the test notification cannot be delivered
    await page.route('**/api/notifications/extensions/apprise', (route) => route.fulfill({ status: 400 }));
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Notifications' }).click();
    await page.getByRole('button', { name: 'Add extension' }).click();
    await page.getByRole('tabpanel', { name: 'Apprise' }).getByLabel('Name', { exact: true }).fill('Unreachable');
    await page.getByLabel('Service Url').fill('ntfy://does-not-exist/topic');
    await page.getByRole('button', { name: 'Add', exact: true }).click();
    await expect(toasts(page).filter({ hasText: 'Failed adding extension!' })).toBeVisible();
});

test('adds a notification extension from the fields of a service', async ({ page }) => {
    await page.route('**/api/notifications/extensions/apprise', (route) => route.fulfill({ json: {} }));
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Notifications' }).click();
    await page.getByRole('button', { name: 'Add extension' }).click();
    // the other tabs have fields of the same names, they are only hidden
    const form = page.getByRole('tabpanel', { name: 'Apprise' });
    await form.getByLabel('Name', { exact: true }).fill('Phone');
    await form.getByLabel('Service', { exact: true }).click();
    await page.getByRole('option', { name: 'Gotify' }).click();
    await form.getByLabel('Hostname').fill('https://gotify.example.com/');
    await expect(form.getByText('Some values are still missing')).toBeVisible();
    await form.getByLabel('Token').fill('AbC123');
    // looking at another tab must not throw away what was filled in
    await page.getByRole('tab', { name: 'Discord' }).click();
    await page.getByRole('tab', { name: 'Apprise' }).click();

    const request = page.waitForRequest((r) => r.method() === 'PUT');
    await page.getByRole('button', { name: 'Add', exact: true }).click();
    expect((await request).postDataJSON()).toMatchObject({ name: 'Phone', serviceUrl: 'gotifys://gotify.example.com/AbC123' });
    await expect(toasts(page).filter({ hasText: 'Added extension.' })).toBeVisible();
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
