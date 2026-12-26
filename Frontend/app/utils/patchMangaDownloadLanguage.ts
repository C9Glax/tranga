import type { PatchMangasByMangaIdDownloadLanguageResponses } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';

/** `null` makes the manga follow the global setting again. */
export const patchMangaDownloadLanguage = async (mangaId: string, downloadLanguage: string | null) => {
    const { $tranga, $i18n } = useNuxtApp();
    const toast = useToast();
    try {
        await $tranga<PatchMangasByMangaIdDownloadLanguageResponses>(`/mangas/${mangaId}/downloadLanguage`, {
            method: 'patch',
            body: { downloadLanguage },
        });
        await refreshNuxtData([ApiKeys.Manga.Manga(mangaId), ApiKeys.Manga.List, ApiKeys.Manga.Chapters.List(mangaId)]);
        toast.add({ title: $i18n.t('toast.downloadLanguageChanged'), color: 'success' });
    } catch {
        toast.add({ title: $i18n.t('toast.downloadLanguageChangeFailed'), color: 'error' });
    }
};
