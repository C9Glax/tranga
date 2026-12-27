<template>
    <MangaPage :manga="manga" :loading="statusManga !== 'success'">
        <!-- the wrapper keeps the `h-full` of the list and the table from resolving to the height of the column -->
        <div class="flex flex-col gap-6">
            <DownloadLinkList
                carousel
                :download-links="downloadLinks"
                :loading="statusDownloadLinks !== 'success'"
                :empty-title="$t('manga.noDownloadLinks.title')"
                :empty-description="$t('manga.noDownloadLinks.description')"
                :empty-actions="[moreDownloadLinksAction]" />
            <ChaptersList :chapters="chapters" :loading="statusChapters !== 'success'" />
        </div>
    </MangaPage>
</template>

<script setup lang="ts">
import type { GetMangasByMangaIdChaptersResponse, GetMangasByMangaIdDownloadLinksResponse, GetMangasByMangaIdResponse } from '~/api/tranga';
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

const { data: chapters, status: statusChapters } = useTranga<GetMangasByMangaIdChaptersResponse>(() => `/mangas/${mangaId}/chapters`, {
    key: ApiKeys.Manga.Chapters.List(mangaId),
});

const moreDownloadLinksAction = computed<ButtonProps>(() => ({
    label: t('manga.moreDownloadLinks'),
    to: `/manga/${mangaId}/downloadLinks`,
    icon: 'i-lucide-download',
    variant: 'outline',
    class: 'tour-more-download-links',
}));
</script>
