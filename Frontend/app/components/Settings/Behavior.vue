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
        </UCard>

        <UCard>
            <template #header>
                <p class="font-semibold">{{ $t('settings.behavior.downloads') }}</p>
            </template>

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
import type { ServicesMangaBehaviorSettings } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import { FetchError } from 'ofetch';

const { t } = useI18n();
const toast = useToast();

const { data: settings, refresh } = useTranga<ServicesMangaBehaviorSettings>('/mangas/settings/behavior', {
    key: ApiKeys.BehaviorSettings,
});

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
