/**
 * End-to-end tests against the production build of the frontend. The API is mocked in the browser (e2e/mockApi.ts), so no
 * backend, network or real manga is needed and every run renders the same pixels.
 *
 * The tests also take the README screenshots in ../Screenshots:
 *   npm run test:e2e      tests only
 *   npm run screenshots   tests, and rewrites the screenshots that changed
 *
 * Needs Chromium once: `npx playwright install chromium`. On pull requests CI runs `npm run screenshots` and commits the
 * result (.github/workflows/e2e-frontend.yml), so screenshots rendered on your own system do not have to be committed.
 */
import { defineConfig } from '@playwright/test';

const port = 3100;

export default defineConfig({
    testDir: './e2e',
    snapshotPathTemplate: '../Screenshots/{arg}{ext}',
    forbidOnly: !!process.env.CI,
    reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
    use: {
        baseURL: `http://localhost:${port}`,
        viewport: { width: 1920, height: 1080 },
        colorScheme: 'dark',
        locale: 'en-US',
        timezoneId: 'UTC',
        trace: 'retain-on-failure',
    },
    webServer: {
        command: 'npm run build && node .output/server/index.mjs',
        url: `http://localhost:${port}`,
        env: { PORT: String(port) },
        timeout: 300_000,
        reuseExistingServer: !process.env.CI,
    },
});
