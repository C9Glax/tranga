import { expect, hydrated, test } from './test';

test('asks for the password and sends the token afterwards', async ({ page, api }) => {
    api.authEnabled = true;
    await page.goto('/');
    await expect(page).toHaveURL('/login');
    await hydrated(page);

    await page.getByLabel('Password').first().fill('secret');
    await page.getByRole('button', { name: 'Log in' }).click();

    await expect(page).toHaveURL('/');
    await expect
        .poll(() => api.requests.find((request) => request.url().endsWith('/api/mangas'))?.headers().authorization)
        .toBe('Bearer e2e-token');
});
