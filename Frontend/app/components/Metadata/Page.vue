<template>
    <TrangaPage :manga-id="mangaId">
        <UPageCTA
            v-bind="$props"
            :links="links"
            orientation="horizontal"
            :ui="{ container: 'py-6 sm:py-8 lg:py-8' }"
            class="w-full shrink-0">
            <template #title>
                <div class="flex flex-row gap-2 items-baseline">
                    <p v-if="$props.title">{{ $props.title }}</p>
                    <p v-else-if="metadata?.series">{{ metadata.series }}</p>
                    <p v-if="metadata?.year" class="text-dimmed text-sm">
                        {{ metadata.year }}
                    </p>
                    <USkeleton v-else class="h-lh w-14" />
                </div>
                <div class="flex flex-row gap-4 items-center mt-1">
                    <UBadge
                        v-if="metadata?.status"
                        :label.camel="metadata.status"
                        :color="releaseStatusBadgeColor(metadata.status)"
                        variant="outline" />
                    <USkeleton v-else class="h-lh w-14" />
                    <UBadge v-if="metadata?.nsfw" :label="$t('common.nsfw')" color="error" variant="solid" />
                </div>
            </template>

            <template #description>
                <p v-if="$props.description">{{ $props.description }}</p>
                <div v-else-if="metadata" class="flex flex-col gap-4">
                    <UUser
                        :avatar="{ src: metadataExtensions.getExtension(metadata!.metadataExtensionId)?.iconUrl ?? '/blahaj.png' }"
                        :name="metadataExtensions.getExtension(metadata!.metadataExtensionId)?.name ?? metadata.metadataExtensionId"
                        :description="metadata.identifier"
                        :to="metadata.url ?? undefined"
                        target="_blank" />
                    <UEditor
                        :model-value="metadata.summary"
                        content-type="markdown"
                        :editable="false"
                        :ui="{ base: 'sm:px-0 p-0 px-0 ps-0' }" />
                </div>
                <div v-else class="flex flex-col gap-1">
                    <USkeleton class="h-lh mr-6" />
                    <USkeleton class="h-lh" />
                    <USkeleton class="h-lh mr-12" />
                </div>
            </template>

            <!-- Passes through the slots -->
            <template v-for="(_, slotName) in $slots" #[slotName]="slotProps" :key="slotName">
                <slot v-if="slotName !== 'default'" :name="slotName as unknown" v-bind="slotProps" />
                <MangaCover
                    v-else
                    :file-id="metadata?.coverId"
                    :nsfw="!!metadata?.nsfw"
                    :size="COVER_SIZES.hero"
                    class="aspect-6/9 max-h-sm max-w-sm" />
            </template>
            <MangaCover
                :file-id="metadata?.coverId"
                :nsfw="!!metadata?.nsfw"
                :size="COVER_SIZES.hero"
                class="aspect-6/9 max-h-sm max-w-sm" />
        </UPageCTA>

        <UPageSection :ui="{ container: 'sm:py-8 lg:py-8' }">
            <slot name="default" />
        </UPageSection>
    </TrangaPage>
</template>

<script setup lang="ts">
import { MangaCover, UPageCTA } from '#components';
import type { ButtonProps } from '@nuxt/ui/components/Button.vue';
import type { PageCTAProps, PageCTASlots } from '@nuxt/ui/components/PageCTA.vue';
import type { ServicesMangaMetadata } from '~/api/tranga';
import useMetadataExtensions from '~/composables/MetadataExtension';
import { releaseStatusBadgeColor } from '~/utils/releaseStatusBadgeColor';

export interface MangaPageProps extends PageCTAProps {
    metadata?: ServicesMangaMetadata;
    mangaId?: string;
    actions?: (metadata?: ServicesMangaMetadata) => ButtonProps[] | undefined;
}

const props = defineProps<MangaPageProps>();

const { metadataExtensions } = await useMetadataExtensions();

defineSlots<PageCTASlots>();

const links = computed(() => {
    if (props.actions) return props.actions(props.metadata);
    else return undefined;
});
</script>
