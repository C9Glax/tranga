/** Languages offered as download language (BCP 47). */
const DOWNLOAD_LANGUAGES = [
    'en',
    'de',
    'fr',
    'es',
    'es-419',
    'it',
    'pt',
    'pt-BR',
    'ru',
    'pl',
    'nl',
    'tr',
    'id',
    'vi',
    'th',
    'ar',
    'ja',
    'ko',
    'zh',
    'zh-HK',
    'uk',
    'cs',
    'hu',
];

export const downloadLanguageName = (code: string, locale: string) => new Intl.DisplayNames(locale, { type: 'language' }).of(code) ?? code;

/** Select items for the offered languages, plus `current` if it was set to another one through the API. */
export const downloadLanguageItems = (locale: string, current?: string | null) =>
    (current && !DOWNLOAD_LANGUAGES.includes(current) ? [...DOWNLOAD_LANGUAGES, current] : DOWNLOAD_LANGUAGES).map((code) => ({
        value: code,
        label: downloadLanguageName(code, locale),
    }));
