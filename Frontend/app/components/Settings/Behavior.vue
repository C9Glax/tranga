<template>
    <UPageList class="gap-4">
        <UCard>
            <template #header>
                <p class="font-semibold">{{ $t('settings.behavior.content') }}</p>
            </template>

            <UTooltip :disabled="!settings?.allowNsfwLocked" :text="$t('settings.behavior.allowNsfwLocked')">
                <USwitch
                    :model-value="settings?.allowNsfw ?? false"
                    :disabled="!settings || settings.allowNsfwLocked"
                    :loading="saving"
                    :label="$t('settings.behavior.allowNsfw.label')"
                    :description="$t('settings.behavior.allowNsfw.description')"
                    @update:model-value="setAllowNsfw" />
            </UTooltip>

            <URadioGroup
                v-model="nsfwCoverMode"
                :legend="$t('settings.appearance.nsfwCovers.legend')"
                :items="nsfwCoverOptions"
                value-key="value"
                class="mt-4" />
        </UCard>

        <UCard>
            <template #header>
                <p class="font-semibold">{{ $t('settings.behavior.downloads') }}</p>
            </template>

            <UFormField
                :label="$t('common.downloadLanguage')"
                :description="$t('settings.behavior.downloadLanguageDescription')"
                class="mb-4">
                <USelectMenu
                    :model-value="settings?.downloadLanguage"
                    :items="languageItems"
                    value-key="value"
                    :disabled="!settings || savingLanguage"
                    :loading="savingLanguage"
                    class="w-full sm:w-64"
                    @update:model-value="setDownloadLanguage" />
            </UFormField>

            <form class="flex flex-col items-start gap-3" @submit.prevent="saveScheme">
                <UFormField
                    :label="$t('settings.behavior.chapterNamingScheme.label')"
                    :description="$t('settings.behavior.chapterNamingScheme.description')"
                    class="w-full">
                    <UTooltip :disabled="!settings?.chapterNamingSchemeLocked" :text="$t('settings.behavior.chapterNamingScheme.locked')">
                        <UInput
                            v-model="scheme"
                            :disabled="!settings || settings.chapterNamingSchemeLocked"
                            :maxlength="200"
                            class="w-full font-mono" />
                    </UTooltip>
                    <template #help>
                        <i18n-t keypath="settings.behavior.chapterNamingScheme.default" tag="span">
                            <template #scheme>
                                <code class="whitespace-pre">{{ defaultScheme }}</code>
                            </template>
                        </i18n-t>
                    </template>
                </UFormField>
                <UButton
                    type="submit"
                    :label="$t('common.save')"
                    :disabled="!settings || settings.chapterNamingSchemeLocked"
                    :loading="savingScheme" />
            </form>
        </UCard>
    </UPageList>
</template>

<script setup lang="ts">
import type { RadioGroupItem } from '@nuxt/ui';
import type { ServicesMangaBehaviorSettings } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import { FetchError } from 'ofetch';

const { t, locale } = useI18n();
const toast = useToast();

const { data: settings, refresh } = useTranga<ServicesMangaBehaviorSettings>('/mangas/settings/behavior', {
    key: ApiKeys.BehaviorSettings,
});

const nsfwCoverMode = useNsfwCoverMode();

const nsfwCoverOptions = computed((): (RadioGroupItem & { value: NsfwCoverMode })[] => [
    {
        value: 'show',
        label: t('settings.appearance.nsfwCovers.show.label'),
        description: t('settings.appearance.nsfwCovers.show.description'),
    },
    {
        value: 'click',
        label: t('settings.appearance.nsfwCovers.click.label'),
        description: t('settings.appearance.nsfwCovers.click.description'),
    },
    {
        value: 'hide',
        label: t('settings.appearance.nsfwCovers.hide.label'),
        description: t('settings.appearance.nsfwCovers.hide.description'),
    },
]);

const saving = ref(false);

const showError = (error: unknown) => {
    let description = t('settings.behavior.updateFailedFallback');
    // 400 is the validation of the naming scheme, its body is a list of problems and not a text.
    if (error instanceof FetchError)
        description = error.statusCode === 400 ? t('settings.behavior.chapterNamingScheme.invalid') : (error.data ?? error.message);
    toast.add({ title: t('settings.behavior.updateFailed'), description, color: 'error' });
};

const setAllowNsfw = async (value: boolean | 'indeterminate') => {
    saving.value = true;
    try {
        await useNuxtApp().$tranga('/mangas/settings/behavior', { method: 'patch', body: { allowNsfw: value === true } });
        // Cached source/search data was filtered with the previous value.
        await refreshNuxtData([ApiKeys.DownloadExtensions, ApiKeys.MetadataExtensions]);
    } catch (error: unknown) {
        showError(error);
    } finally {
        await refresh();
        saving.value = false;
    }
};

const languageItems = computed(() => downloadLanguageItems(locale.value, settings.value?.downloadLanguage));

const savingLanguage = ref(false);

const setDownloadLanguage = async (downloadLanguage: string) => {
    savingLanguage.value = true;
    try {
        await useNuxtApp().$tranga('/mangas/settings/behavior', { method: 'patch', body: { downloadLanguage } });
    } catch (error: unknown) {
        showError(error);
    } finally {
        await refresh();
        savingLanguage.value = false;
    }
};

// Only shown below the input, the default itself is in Common/Settings/Settings.cs.
const defaultScheme = '?V(Vol. %V ) Ch. %C?T( - %T)';

const scheme = ref('');
watch(
    () => settings.value?.chapterNamingScheme,
    (value) => (scheme.value = value ?? ''),
    { immediate: true },
);

const savingScheme = ref(false);

const saveScheme = async () => {
    savingScheme.value = true;
    try {
        await useNuxtApp().$tranga('/mangas/settings/behavior', { method: 'patch', body: { chapterNamingScheme: scheme.value } });
        toast.add({ title: t('settings.behavior.chapterNamingScheme.saved'), color: 'success' });
        await refresh();
    } catch (error: unknown) {
        showError(error);
    } finally {
        savingScheme.value = false;
    }
};
</script>
