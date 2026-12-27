<template>
    <UBlogPost
        :title="downloadLink.series"
        :description="downloadLink.summary ?? undefined"
        :image="{ src: coverSrc, loading: 'lazy' }"
        external
        class="max-w-90 max-h-120"
        :ui="{
            header: 'aspect-[13/9]',
            image: `object-center ${downloadLink.nsfw && nsfwCoverMode !== 'show' ? 'blur-md' : ''}`,
            description: 'h-30 text-ellipsis overflow-hidden',
        }">
        <template #title>
            <TrangaTitle :title="downloadLink.series" />
        </template>
        <template #badge>
            <UBadge v-if="downloadLink.language" :label="downloadLink.language" />
            <UBadge v-if="downloadLink.nsfw" :label="$t('common.nsfw')" color="error" variant="solid" />
        </template>
        <template #authors>
            <div class="flex flex-row items-center gap-4">
                <UUser
                    :avatar="{
                        src:
                            downloadExtensions?.find((e) => e.downloadExtensionsId == downloadLink.downloadExtensionId)?.iconUrl ??
                            '/blahaj.png',
                    }"
                    :name="
                        downloadExtensions?.find((e) => e.downloadExtensionsId == downloadLink.downloadExtensionId)?.name ??
                        downloadLink.downloadExtensionId
                    "
                    :description="downloadLink.identifier"
                    :to="downloadLink.url ?? undefined"
                    target="_blank"
                    :ui="{ description: 'truncate h-lh max-w-24' }" />
                <!-- the arrow keys are the input's: a carousel around the card would scroll on them -->
                <UFieldGroup v-if="mDl">
                    <UButton
                        v-if="!mDl.matched"
                        variant="soft"
                        :label="$t('downloadLinks.match')"
                        class="tour-match-download-link"
                        @click="updateMatch(true)" />
                    <UButton v-if="mDl.matched" variant="outline" :label="$t('downloadLinks.unmatch')" @click="updateMatch(false)" />
                    <UInputNumber
                        :default-value="mDl.priority as number"
                        @keydown.left.stop
                        @keydown.right.stop
                        @update:model-value="(v: number | undefined) => updateMatch(undefined, v)" />
                </UFieldGroup>
            </div>
        </template>
    </UBlogPost>
</template>

<script setup lang="ts">
import useDownloadExtensions from '~/composables/DownloadExtension';
import type { ServicesMangaMangaDownloadLink, ServicesMangaPatchMangaDownloadLinkRequest } from '~/api/tranga';
import { patchMangaDownloadLink } from '~/utils/patchMangaDownloadLink';

const nsfwCoverMode = useNsfwCoverMode();

const props = defineProps<{ downloadLink: ServicesMangaMangaDownloadLink }>();

const mDl = computed(() => props.downloadLink as ServicesMangaMangaDownloadLink | undefined);

const { downloadExtensions } = await useDownloadExtensions();

const coverSrc = useAuthedImageUrl(() =>
    props.downloadLink.coverId ? withCoverSize(`/mangas/files/${props.downloadLink.coverId}`, COVER_SIZES.blogCard) : undefined,
);

const updateMatch = async (matched?: boolean, priority?: number) => {
    if (!mDl.value) return;
    if (matched === undefined && priority === undefined) return;
    const data: ServicesMangaPatchMangaDownloadLinkRequest = {
        matched: matched ?? mDl.value.matched,
        priority: priority ?? mDl.value.priority,
    };
    await patchMangaDownloadLink(props.downloadLink.downloadId, mDl.value.mangaId, data);
    await navigateTo(`/manga/${mDl.value.mangaId}`);
};
</script>
