import type { NavigationMenuItem } from '@nuxt/ui/components/NavigationMenu.vue';
import type { GetLibrariesMappingsByMangaIdResponse } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import { removeManga } from '~/utils/removeManga';
import { syncMangaToKomga } from '~/utils/syncMangaToKomga';

/** The sidebar section of a manga, the same on every page that is about it. Empty without a manga. */
export function useMangaNavigation(mangaId: MaybeRefOrGetter<string | undefined>) {
    const { t } = useI18n();
    const { $tranga } = useNuxtApp();

    const { data: libraryMappings } = useAsyncData(
        () => ApiKeys.Libraries.Mapping(toValue(mangaId) ?? ''),
        async () => {
            const id = toValue(mangaId);
            return id ? await $tranga<GetLibrariesMappingsByMangaIdResponse>(`/libraries/mappings/${id}`) : [];
        },
        { server: false },
    );

    return computed((): NavigationMenuItem[] => {
        const id = toValue(mangaId);
        if (!id) return [];

        return [
            { label: t('manga.nav.manga'), type: 'label' },
            { label: t('manga.nav.manga'), to: `/manga/${id}`, icon: 'i-lucide-book' },
            { label: t('manga.nav.metadataEntries'), to: `/manga/${id}/metadataEntries`, icon: 'i-lucide-list' },
            { label: t('manga.nav.tasks'), to: `/tasks?manga=${id}`, icon: 'i-lucide-biceps-flexed' },
            { label: t('manga.nav.downloads'), to: `/manga/${id}/downloads`, icon: 'i-lucide-cloud-download' },
            { label: t('common.chapters'), to: `/manga/${id}/chapters`, icon: 'i-lucide-list-checks' },
            ...(libraryMappings.value ?? []).map((mapping): NavigationMenuItem => ({
                label: t('manga.viewInLibrary'),
                to: mapping.seriesUrl,
                icon: 'i-lucide-external-link',
                target: '_blank',
            })),
            { label: t('manga.nav.actions'), type: 'label' },
            { label: t('manga.moreDownloadLinks'), to: `/manga/${id}/downloadLinks`, icon: 'i-lucide-download' },
            { label: t('manga.syncToLibrary'), icon: 'i-lucide-refresh-cw', onSelect: () => void syncMangaToKomga(id) },
            { label: t('manga.mergeInto'), to: `/manga/${id}/merge`, icon: 'i-lucide-git-merge' },
            { label: t('manga.remove'), icon: 'i-lucide-trash-2', onSelect: () => void removeManga(id) },
        ];
    });
}
