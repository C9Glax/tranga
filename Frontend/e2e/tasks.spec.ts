import { expect, screenshot, test, visit } from './test';

test('lists the tasks, chapter downloads grouped by manga', async ({ page }) => {
    await visit(page, '/tasks');
    await expect(page.getByText('2 chapters')).toBeVisible();
    await expect(page.getByText('File cleanup')).toBeVisible();
    await screenshot(page, 'tasks');
});
