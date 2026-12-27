<template>
    <TrangaList :loading="loading" :empty="!downloadLinks || downloadLinks.length < 1">
        <!-- the padding is where the arrows go from `sm` up, below that they lie on the covers -->
        <div v-if="carousel" class="w-full min-w-0 sm:px-12">
            <UCarousel
                v-slot="{ item }"
                :items="downloadLinks"
                arrows
                align="start"
                :ui="{ item: 'basis-full sm:basis-94', prev: 'max-sm:top-1/4', next: 'max-sm:top-1/4' }">
                <DownloadLinkListCard :key="item.downloadId" :download-link="item" />
            </UCarousel>
        </div>
        <template v-else>
            <DownloadLinkListCard v-for="downloadLink in downloadLinks" :key="downloadLink.downloadId" :download-link="downloadLink" />
        </template>

        <template #empty>
            <UEmpty icon="i-lucide-download" :title="emptyTitle" :description="emptyDescription" :actions="emptyActions" class="mt-4" />
        </template>
    </TrangaList>
</template>

<script setup lang="ts">
import type { ServicesMangaMangaDownloadLink } from '~/api/tranga';
import type { ButtonProps } from '@nuxt/ui/components/Button.vue';

defineProps<{
    /** One row to swipe through instead of a wrapping grid. */
    carousel?: boolean;
    loading?: boolean;
    downloadLinks?: ServicesMangaMangaDownloadLink[];
    emptyTitle?: string;
    emptyDescription?: string;
    emptyActions?: ButtonProps[];
}>();
</script>
