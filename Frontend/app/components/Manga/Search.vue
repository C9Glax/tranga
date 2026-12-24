<template>
    <ClientOnly>
        <UDashboardSearch
            v-model:search-term="searchTerm"
            :color-mode="false"
            :placeholder="$t('manga.search.placeholder', { example: randomManga })"
            :groups="displayManga"
            :ui="{ modal: 'sm:h-auto max-h-full' }"
            :loading="loading"
            loading-icon="i-lucide-loader-pinwheel"
            :virtualize="{ estimateSize: ROW_HEIGHT }"
            close
            overlay
            dismissible
            :search-delay="0"
            @update:search-term="debounceSearch">
            <template #item-leading="{ item }">
                <!-- Keyed so a reused row doesn't keep the previous title's revealed NSFW state. -->
                <MangaCover
                    :key="item?.fileId ?? item?.mangaId"
                    :file-id="item?.fileId"
                    :manga-id="item?.mangaId"
                    :nsfw="!!item?.nsfw"
                    :size="COVER_SIZES.thumbnail"
                    class="h-24 w-16 shrink-0 rounded" />
            </template>
            <template #footer>
                <UProgress v-if="!loading && !debounceTimeout" :model-value="0" />
                <UProgress v-else-if="loading" animation="swing" />
                <UProgress v-else-if="!loading" :max="DEBOUNCE_TIME" :model-value="progressValue" inverted />
                <UProgress v-else :model-value="100" />
                <UCheckboxGroup
                    v-model="selectedExtensions"
                    :legend="$t('manga.search.searchOn')"
                    orientation="horizontal"
                    color="secondary"
                    :items="metadataExtensions.extensions"
                    label-key="name"
                    value-key="metadataExtensionId" />
            </template>
        </UDashboardSearch>
    </ClientOnly>
</template>

<script setup lang="ts">
import type { ServicesMangaMetadataExtension, GetMangasResponse, PostMangasSearchResponse, ServicesMangaMetadata } from '~/api/tranga';
import useMetadataExtensions from '~/composables/MetadataExtension';
import { ApiKeys } from '~/composables/ApiKeys';
import type { CommandPaletteGroup, CommandPaletteItem } from '@nuxt/ui/components/CommandPalette.vue';
import { MangaCover } from '#components';

const { t } = useI18n();

const searchTerm = ref<string>();

const { metadataExtensions } = await useMetadataExtensions();
watch(
    metadataExtensions,
    () =>
        (selectedExtensions.value =
            metadataExtensions.value.extensions?.map((e: ServicesMangaMetadataExtension) => e.metadataExtensionId as string) ?? []),
);
const selectedExtensions = ref<string[]>(
    metadataExtensions.value.extensions?.map((e: ServicesMangaMetadataExtension) => e.metadataExtensionId as string) ?? [],
);

const displayManga = computed((): CommandPaletteGroup<CommandPaletteItem>[] => [...matchedManga.value, ...searchResultItems.value]);

interface MyCommandPaletteItem extends CommandPaletteItem {
    fileId?: string | null;
    mangaId?: string | null;
    nsfw?: boolean | null;
}

// Cover (h-24) plus the item's padding. Virtualized rows are positioned by this value, they aren't measured.
const ROW_HEIGHT = 108;

// No selection searches every connector, so it filters nothing either.
const isSelected = (metadataExtensionId?: string) =>
    !metadataExtensionId || !selectedExtensions.value.length || selectedExtensions.value.includes(metadataExtensionId);

const matchedManga = computed((): CommandPaletteGroup<MyCommandPaletteItem>[] => [
    {
        id: 'localResults',
        label: t('manga.search.localManga'),
        items: data.value
            ?.filter((manga) => isSelected(manga.metadataEntry?.metadataExtensionId))
            .map((manga) => ({
                label: manga.metadataEntry?.series,
                description: manga.metadataEntry?.summary ?? undefined,
                suffix: metadataExtensions.value.getExtension(manga.metadataEntry?.metadataExtensionId)?.name ?? undefined,
                onSelect: () => navigateTo(`/manga/${manga.mangaId}`),
                fileId: manga.metadataEntry?.coverId,
                mangaId: manga.mangaId,
                nsfw: manga.metadataEntry?.nsfw,
            })),
    },
]);
const { data } = await useTranga<GetMangasResponse>('/mangas', { key: ApiKeys.Manga.List });

const loading = ref(false);
const searchResult = ref<ServicesMangaMetadata[]>();
const searchResultItems = computed((): CommandPaletteGroup<MyCommandPaletteItem>[] => [
    {
        id: 'searchResults',
        label: t('manga.search.searchResults'),
        // A pasted link never fuzzy-matches the title of the manga it resolved to, so don't filter those results client-side.
        ignoreFilter: isUrl(searchTerm.value),
        // A pasted link names its connector itself, so the selection doesn't apply to it.
        items: searchResult.value
            ?.filter((manga) => isUrl(searchTerm.value) || isSelected(manga.metadataExtensionId))
            .map((manga) => ({
                label: manga?.series,
                description: manga?.summary ?? undefined,
                suffix: metadataExtensions.value.getExtension(manga?.metadataExtensionId)?.name ?? undefined,
                onSelect: () => navigateTo(`/metadata/${manga.metadataId}`),
                fileId: manga.coverId,
                nsfw: manga.nsfw,
            })),
    },
]);

// Unchecking only filters what is shown. A connector left out of the last search has to be asked first.
let searchedExtensions: string[] = [];
watch(selectedExtensions, (ids) => {
    if (searchTerm.value && ids.some((id) => !searchedExtensions.includes(id))) debounceSearch(searchTerm.value);
});

const search = async (title: string) => {
    try {
        loading.value = true;
        searchedExtensions = selectedExtensions.value;
        const { data } = await useTranga<PostMangasSearchResponse>('/mangas/search', {
            body: { searchQuery: { title }, metadataExtensionIds: searchedExtensions },
            method: 'POST',
        });
        searchResult.value = data.value;
    } finally {
        loading.value = false;
    }
};

const isUrl = (term?: string) => !!term && /^https?:\/\/\S+$/i.test(term.trim());

const DEBOUNCE_TIME = 1000;
const countDown = ref();
const progressValue = ref(DEBOUNCE_TIME);
const debounceTimeout = ref();
const debounceSearch = (searchTerm?: string) => {
    clearTimeout(debounceTimeout.value);
    clearInterval(countDown.value);
    progressValue.value = DEBOUNCE_TIME;
    if (isUrl(searchTerm)) {
        // A pasted link is complete as-is, no need to wait for further typing.
        debounceTimeout.value = undefined;
        progressValue.value = 0;
        search(searchTerm!.trim());
        return;
    }
    debounceTimeout.value = setTimeout(() => {
        if (searchTerm) search(searchTerm);
    }, DEBOUNCE_TIME);
    countDown.value = setInterval(() => {
        if (progressValue.value < 15) {
            clearInterval(countDown.value);
            progressValue.value = 0;
            return;
        }
        progressValue.value -= 15; // seems like its pretty slow to do this
    }, 10);
};

const randomManga = computed(() => placeholders[Math.floor(Math.random() * placeholders.length)]!);
const placeholders = [
    'Berserk',
    'One Piece',
    'Haikyuu!!',
    '86: Eighty Six',
    'Sousou no Frieren',
    'Destiny Unchain Online',
    'Kumo desu ga, Nani ka?',
];
</script>
