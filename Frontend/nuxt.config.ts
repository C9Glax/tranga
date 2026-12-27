// @ts-expect-error no Node types in this project (see e2e/tsconfig.json)
import { execSync } from 'node:child_process';
import { gitDescribeSync } from 'git-describe';

declare const process: { env: Record<string, string | undefined> };

// https://nuxt.com/docs/api/configuration/nuxt-config

const gitInfo = (() => {
    try {
        // git-describe only looks at "v*" tags by default, releases are also tagged without the "v"
        return gitDescribeSync({ dirtySemver: false, match: '*' });
    } catch {
        return null;
    }
})();

// git-describe does not report the branch
const gitBranch = (() => {
    try {
        return execSync('git rev-parse --abbrev-ref HEAD', { stdio: ['ignore', 'pipe', 'ignore'] })
            .toString()
            .trim();
    } catch {
        return null;
    }
})();

export default defineNuxtConfig({
    modules: ['@nuxt/eslint', '@nuxt/ui', '@nuxtjs/i18n'],

    devtools: { enabled: true },

    app: { head: { title: 'Tranga', htmlAttrs: { lang: 'en' }, link: [{ rel: 'icon', type: 'image/png', href: '/blahaj.png' }] } },

    css: ['~/assets/css/main.css'],

    // Registers UContentToc, which Nuxt UI otherwise only does if @nuxt/content is installed.
    ui: { content: true },

    runtimeConfig: {
        // Populated at runtime from NUXT_SCALAR_DOCS_URL (see Tranga.AppHost/AppHost.cs and
        // https://nuxt.com/docs/4.x/directory-structure/env) - the empty string is just the config-time default.
        scalarDocsUrl: '',
        public: {
            api: { baseUrl: '' },
            // The Docker image is built without .git, there these come from build args (see Dockerfile).
            // git describe appends the commit hash ("1.5-12-gabc1234"), it has its own column
            appVersion: (process.env.GIT_VERSION || gitInfo?.semverString || gitInfo?.raw || 'unknown').replace(
                /[-.]g[0-9a-f]+(?=-dirty$|$)/,
                '',
            ),
            // git-describe prefixes the hash with "g"
            appCommit: process.env.GIT_COMMIT || gitInfo?.hash?.replace(/^g/, '').slice(0, 8) || 'unknown',
            appBranch: process.env.GIT_BRANCH || gitBranch || 'unknown',
        },
    },

    compatibilityDate: '2025-01-15',

    vite: { server: { allowedHosts: ['host.docker.internal', 'aspire.dev.internal'] } },

    eslint: { config: { stylistic: { semi: true, arrowParens: true, braceStyle: '1tbs', indent: 4, commaDangle: 'always-multiline' } } },

    // Translations live in i18n/locales/<code>.json and are managed through Weblate: only en.json is edited by hand (rules
    // in i18n/i18n.config.ts). Weblate adds a new language's file (BCP 47 code, e.g. pt-BR) in a pull request; add it to
    // `locales` below once a reasonable part is translated, since it then shows in the language picker. `name` is the
    // language written in itself, `language` sets <html lang> and date formats. Nuxt UI picks its own translations by code.
    i18n: {
        strategy: 'no_prefix',
        defaultLocale: 'en',
        // `langDir` is resolved relative to the `i18n/` directory.
        locales: [
            { code: 'en', language: 'en-US', name: 'English', file: 'en.json' },
            { code: 'de', language: 'de-DE', name: 'Deutsch', file: 'de.json' },
        ],
        langDir: 'locales',
        detectBrowserLanguage: { useCookie: true, cookieKey: 'tranga-locale', fallbackLocale: 'en' },
    },
});
