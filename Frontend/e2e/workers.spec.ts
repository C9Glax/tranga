import { expect, test, visit } from './test';

const taskLog = /\/tasks\/[0-9a-f-]{36}$/;

test('opens the log of the running task from the current task cell', async ({ page }) => {
    await visit(page, '/workers');
    const cell = page.getByRole('row').filter({ hasText: 'Busy' }).getByRole('cell').nth(2);
    // the padding of the cell, next to its content
    await cell.click({ position: { x: 4, y: 4 } });
    await expect(page).toHaveURL(taskLog);

    await page.goBack();
    await page.getByRole('link', { name: 'Open task log' }).click();
    await expect(page).toHaveURL(taskLog);

    // the manga in the cell still leads to the manga
    await page.goBack();
    await cell.getByRole('link', { name: 'The Moonlit Cartographer' }).click();
    await expect(page).toHaveURL(/\/manga\//);
});
