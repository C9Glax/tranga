import { expect, screenshot, test, visit } from './test';

test('lists the tasks, chapter downloads grouped by manga', async ({ page }) => {
    await visit(page, '/tasks');
    await expect(page.getByText('2 chapters')).toBeVisible();
    await expect(page.getByText('File cleanup')).toBeVisible();
    await screenshot(page, 'tasks');
});

test('opens the logs of a task from anywhere on its row', async ({ page }) => {
    await visit(page, '/tasks');
    const row = page.getByRole('row').filter({ hasText: 'File cleanup' });
    await row.getByText('01:00:00').click();
    await expect(page).toHaveURL(/\/tasks\/[0-9a-f-]{36}$/);
});

test('expands a chapter group from anywhere on its row', async ({ page }) => {
    await visit(page, '/tasks');
    await page.getByText('2 chapters').click();
    await expect(page.getByRole('row').filter({ hasText: 'Running' })).toBeVisible();
    await expect(page).toHaveURL(/\/tasks$/);
});

test('filters from the column headers and the preset tags', async ({ page }) => {
    await visit(page, '/tasks');
    const preset = page.getByRole('button', { name: 'Active Downloads' });
    await preset.click();
    await expect(preset).toHaveAttribute('aria-pressed', 'true');
    await expect(page).toHaveURL(/type=DownloadChapterTask/);
    await preset.click();
    await expect(page).toHaveURL(/\/tasks$/);

    // another preset replaces the filters of the one before
    const failed = page.getByRole('button', { name: 'Failed Tasks' });
    await preset.click();
    await failed.click();
    await expect(page).toHaveURL(/\/tasks\?state=Failed$/);
    await expect(failed).toHaveAttribute('aria-pressed', 'true');
    await expect(preset).toHaveAttribute('aria-pressed', 'false');
    await failed.click();
    await expect(page).toHaveURL(/\/tasks$/);

    // the list stays open to pick several
    await page.getByRole('columnheader', { name: 'State' }).getByRole('button').click();
    await page.getByRole('option', { name: 'Failed' }).click();
    await page.getByRole('option', { name: 'Running' }).click();
    await expect(page).toHaveURL(/state=Failed(,|%2C)Running/);
    await page.keyboard.press('Escape');

    await page.getByRole('button', { name: 'Clear filters' }).click();
    await expect(page).toHaveURL(/\/tasks$/);

    const manga = page.getByRole('columnheader', { name: 'Manga' });
    await manga.getByRole('button').first().click();
    await page.getByRole('option', { name: 'The Moonlit Cartographer' }).click();
    await expect(page).toHaveURL(/manga=/);
    await manga.locator('[data-slot="trailingClear"]').click();
    await expect(page).toHaveURL(/\/tasks$/);
});
