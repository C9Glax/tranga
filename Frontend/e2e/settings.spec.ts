import { expect, screenshot, test, toasts, visit } from './test';

test('shows the appearance settings', async ({ page }) => {
    await visit(page, '/settings');
    await page.getByRole('tab', { name: 'Appearance' }).click();
    await expect(page.getByRole('radio')).toHaveCount(3);
    await screenshot(page, 'settings-appearance');
});

test('adds a custom source from an example', async ({ page, api }) => {
    await visit(page, '/settings/sources');
    await expect(page.getByText('MANGA Plus')).toBeVisible();
    await screenshot(page, 'settings-sources');

    await page.getByRole('link', { name: 'Add custom source' }).click();
    await page.getByRole('button', { name: 'Start from an example' }).click();
    await page.getByRole('menuitem', { name: /weebcentral/i }).click();
    await expect(toasts(page).filter({ hasText: 'Loaded example' }).first()).toBeVisible();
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
