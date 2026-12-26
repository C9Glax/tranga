<template>
    <UPageList class="gap-2">
        <UCollapsible :open="open">
            <UButton
                :label="$t('settings.notifications.add')"
                color="neutral"
                variant="subtle"
                trailing-icon="i-lucide-chevron-down"
                block
                @click="open = !open" />

            <template #content>
                <!-- Cards clip their content by default, the table of contents could not stick to the top then. -->
                <UCard class="m-0.5 mt-2" :ui="{ root: 'overflow-visible' }">
                    <div class="flex flex-col gap-4">
                        <NotificationAppriseForm v-model:name="state.name" v-model:service-url="state.serviceUrl" />
                        <div class="flex flex-row gap-4 justify-end">
                            <UButton
                                :label="$t('common.cancel')"
                                color="secondary"
                                variant="soft"
                                @click="
                                    () => {
                                        state = {};
                                        open = false;
                                    }
                                " />
                            <UButton
                                :label="$t('common.add')"
                                :disabled="!state.name?.trim() || !state.serviceUrl?.trim()"
                                loading-auto
                                icon="i-lucide-plus"
                                @click="createExtension" />
                        </div>
                    </div>
                </UCard>
            </template>
        </UCollapsible>
        <NotificationExtensionCard v-for="extension in extensions" :key="extension.id" :extension="extension" />
    </UPageList>
</template>

<script setup lang="ts">
import type {
    GetNotificationsExtensionsResponse,
    PutNotificationsExtensionsResponses,
    ServicesNotificationsPutExtensionRequest,
} from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import Notifications = ApiKeys.Notifications;

const { t } = useI18n();
const toast = useToast();

const open = ref(false);

const { data: extensions } = useTranga<GetNotificationsExtensionsResponse>('/notifications/extensions', { key: Notifications.Extensions });

const state = ref<Partial<ServicesNotificationsPutExtensionRequest>>({});

const createExtension = async () => {
    try {
        await useNuxtApp().$tranga<PutNotificationsExtensionsResponses>('/notifications/extensions', { method: 'put', body: state.value });
    } catch {
        // $tranga throws on error responses, e.g. when the test notification could not be sent.
        toast.add({ title: t('settings.notifications.toast.addFailed'), color: 'error' });
        return;
    }

    await refreshNuxtData(ApiKeys.Notifications.Extensions);
    toast.add({ title: t('settings.notifications.toast.added'), color: 'success' });
    state.value = {};
    open.value = false;
};
</script>
