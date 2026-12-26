<template>
    <TrangaPage>
        <div class="flex flex-col-reverse xl:flex-row gap-6 py-6 sm:py-8">
            <div class="flex-1 min-w-0 md:pe-6">
                <slot name="default" />
            </div>
            <div class="flex-1 w-full xl:max-w-130 flex flex-col gap-4 items-center xl:items-start">
                <MangaCover
                    :file-id="manga?.metadataEntry?.coverId"
                    :manga-id="manga?.mangaId"
                    :nsfw="!!manga?.metadataEntry?.nsfw"
                    :size="COVER_SIZES.hero"
                    class="aspect-6/9 w-full max-w-2xs mx-auto md:mx-0" />

                <div class="flex flex-col gap-2">
                    <div class="flex flex-row gap-2 items-baseline flex-wrap">
                        <TrangaTitle v-if="displayTitle" :title="displayTitle" class="text-lg font-semibold" />
                        <USkeleton v-else class="h-lh w-14" />
                        <p v-if="manga?.metadataEntry?.year" class="text-dimmed text-sm">
                            {{ manga.metadataEntry?.year }}
                        </p>
                    </div>
                    <div class="flex flex-row gap-2 items-center flex-wrap">
                        <UBadge
                            v-if="manga?.metadataEntry?.status"
                            :label.camel="manga.metadataEntry.status"
                            :color="releaseStatusBadgeColor(manga.metadataEntry.status)"
                            variant="outline" />
                        <USkeleton v-else class="h-lh w-14" />
                        <UBadge v-if="manga?.metadataEntry?.nsfw" :label="$t('common.nsfw')" color="error" variant="solid" />
                        <UBadge
                            v-if="manga"
                            :label="manga.monitored ? $t('manga.monitored') : $t('manga.notMonitored')"
                            :color="manga.monitored ? 'success' : 'neutral'"
                            :variant="manga.monitored ? 'solid' : 'outline'"
                            class="cursor-pointer select-none"
                            :class="{ 'opacity-50 pointer-events-none': togglingMonitored }"
                            @click="toggleMonitored" />
                    </div>
                    <div v-if="manga" ref="download-language" class="sm:w-64">
                        <UFormField :label="$t('common.downloadLanguage')">
                            <USelectMenu
                                :model-value="manga.downloadLanguage ?? GLOBAL_LANGUAGE"
                                :items="languageItems"
                                value-key="value"
                                :loading="savingLanguage"
                                :disabled="savingLanguage"
                                class="w-full"
                                :ui="{ content: 'tour-download-language-options' }"
                                @update:model-value="setDownloadLanguage" />
                        </UFormField>
                    </div>
                    <UUser
                        v-if="manga?.metadataEntry"
                        :avatar="{
                            src: metadataExtensions.getExtension(manga.metadataEntry.metadataExtensionId)?.iconUrl ?? '/blahaj.png',
                        }"
                        :name="
                            metadataExtensions.getExtension(manga.metadataEntry.metadataExtensionId)?.name ??
                            manga.metadataEntry.metadataExtensionId
                        "
                        :description="manga.metadataEntry.identifier"
                        :to="manga.metadataEntry.url ?? undefined"
                        target="_blank" />
                    <USkeleton v-else class="h-lh w-32" />
                </div>

                <p v-if="$props.description">{{ $props.description }}</p>
                <UEditor
                    v-else-if="manga?.metadataEntry"
                    :model-value="manga.metadataEntry.summary"
                    content-type="markdown"
                    :editable="false"
                    :ui="{ base: 'sm:px-0 p-0 px-0 ps-0' }" />
                <div v-else class="flex flex-col gap-1">
                    <USkeleton class="h-lh mr-6" />
                    <USkeleton class="h-lh" />
                    <USkeleton class="h-lh mr-12" />
                </div>
            </div>
        </div>
    </TrangaPage>
</template>

<script setup lang="ts">
import { MangaCover } from '#components';
import type { ServicesMangaBehaviorSettings, ServicesMangaManga } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import { releaseStatusBadgeColor } from '~/utils/releaseStatusBadgeColor';
import useMetadataExtensions from '~/composables/MetadataExtension';

export interface MangaPageProps {
    title?: string;
    description?: string;
    manga?: ServicesMangaManga;
}

const props = defineProps<MangaPageProps>();

const displayTitle = computed(() => props.title ?? props.manga?.metadataEntry?.series);

const togglingMonitored = ref(false);
const toggleMonitored = async () => {
    if (!props.manga?.mangaId || togglingMonitored.value) return;
    togglingMonitored.value = true;
    try {
        await patchMangaMonitored(props.manga.mangaId, !props.manga.monitored);
    } finally {
        togglingMonitored.value = false;
    }
};

// select items cannot have a null value
const GLOBAL_LANGUAGE = 'global';

useTourTargetRef('download-language');

const { t, locale } = useI18n();
const { data: settings } = useTranga<ServicesMangaBehaviorSettings>('/mangas/settings/behavior', { key: ApiKeys.BehaviorSettings });
const languageItems = computed(() => {
    const global = settings.value?.downloadLanguage;
    const language = global ? downloadLanguageName(global, locale.value) : '…';
    return [
        { value: GLOBAL_LANGUAGE, label: t('manga.defaultDownloadLanguage', { language }) },
        ...downloadLanguageItems(locale.value, props.manga?.downloadLanguage),
    ];
});

const savingLanguage = ref(false);
const setDownloadLanguage = async (value: string) => {
    if (!props.manga?.mangaId) return;
    savingLanguage.value = true;
    try {
        await patchMangaDownloadLanguage(props.manga.mangaId, value === GLOBAL_LANGUAGE ? null : value);
    } finally {
        savingLanguage.value = false;
    }
};

const { metadataExtensions } = await useMetadataExtensions();
</script>
