<template>
    <MangaPage :manga="manga" :loading="statusManga !== 'success'">
        <DownloadLinkList
            :download-links="downloadLinks"
            :loading="statusDownloadLinks !== 'success'"
            :empty-title="$t('manga.noDownloadLinks.title')"
            :empty-description="$t('manga.noDownloadLinks.description')"
            :empty-actions="[moreDownloadLinksAction]" />
    </MangaPage>
</template>

<script setup lang="ts">
import type { GetMangasByMangaIdDownloadLinksResponse, GetMangasByMangaIdResponse } from '~/api/tranga';
import type { ButtonProps } from '@nuxt/ui/components/Button.vue';
import { ApiKeys } from '~/composables/ApiKeys';

const mangaId = useRoute().params.mangaId as string;
const { t } = useI18n();

const { data: manga, status: statusManga } = await useTranga<GetMangasByMangaIdResponse>(() => `/mangas/${mangaId}`, {
    key: ApiKeys.Manga.Manga(mangaId),
});

const { data: downloadLinks, status: statusDownloadLinks } = useTranga<GetMangasByMangaIdDownloadLinksResponse>(
    () => `/mangas/${mangaId}/downloadLinks`,
    { key: ApiKeys.Manga.DownloadLinks(mangaId) },
);

const moreDownloadLinksAction = computed<ButtonProps>(() => ({
    label: t('manga.moreDownloadLinks'),
    to: `/manga/${mangaId}/downloadLinks`,
    icon: 'i-lucide-download',
    variant: 'outline',
    class: 'tour-more-download-links',
}));
</script>
