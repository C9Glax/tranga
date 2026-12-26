<template>
    <TrangaPage rimless>
        <ChaptersList :chapters="data" :loading="status !== 'success'" />
    </TrangaPage>
</template>

<script setup lang="ts">
import type { GetMangasByMangaIdChaptersResponse } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';

const mangaId = useRoute().params.mangaId as string;

const { data, status } = await useTranga<GetMangasByMangaIdChaptersResponse>(() => `/mangas/${mangaId}/chapters`, {
    key: ApiKeys.Manga.Chapters.List(mangaId),
});
</script>
