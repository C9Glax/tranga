import type { MessageResolver, PathValue } from 'vue-i18n';

// Writing texts (`npm run lint` rejects raw text in templates and keys missing from en.json):
// - Only en.json is edited by hand. Use `$t('common.delete')`, `useI18n().t`, or `useNuxtApp().$i18n.t` in utils/plugins.
// - Keys are nested, at least `area.thing` (see resolveMessage). Texts used in several places go into `common.*`.
// - No concatenated sentences: use parameters (`"Created {date}"`), or <i18n-t> for markup inside a sentence
//   (see Manga/MergeConfirm.vue).
// - Plurals use the pipe syntax: `"{count} chapter | {count} chapters"` with `t('key', n)`.
// - `{`, `@` and `|` are message syntax: to show `{id}` literally, pass it in as a parameter (`t('key', { id: '{id}' })`).
// - Selectors, regular expressions, URLs, file formats and brand names are written directly, not translated.
// - Dynamic keys (`tasks.state.${state}.label`) are not checked: add every variant to en.json.
// - Format dates with `useI18n().locale` (utils/getRelativeTime.ts, components/Tranga/Time.vue).
// - If the meaning of a translated text changes, use a new key so old translations do not show for the new sentence.

/**
 * Looks a message up by its dotted path (`settings.appearance.language.title`) in the nested message object.
 *
 * Unlike the default resolver, a blank message ("") counts as missing. Weblate writes strings that are not translated yet
 * as empty strings, and vue-i18n would show those as nothing at all instead of falling back to English. (Only keys with
 * at least one dot are covered: vue-i18n looks a key up directly in the messages once the resolver found nothing, so all
 * keys have to be nested.)
 */
const resolveMessage: MessageResolver = (messages: unknown, path: string): PathValue => {
    let value: unknown = messages;
    for (const part of path.split('.')) {
        if (value === null || typeof value !== 'object') return null;
        value = (value as Record<string, unknown>)[part];
    }
    if (typeof value === 'string') return value === '' ? null : value;
    return typeof value === 'object' ? (value as PathValue) : null;
};

export default defineI18nConfig(() => ({ legacy: false, fallbackLocale: 'en', messageResolver: resolveMessage }));
