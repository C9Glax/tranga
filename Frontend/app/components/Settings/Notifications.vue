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
                <UCard class="m-0.5 mt-2">
                    <div class="flex flex-col gap-4">
                        <UTabs
                            v-model="active"
                            :items="items"
                            orientation="vertical"
                            value-key="slot"
                            :unmount-on-hide="false"
                            class="min-h-62"
                            :ui="{ root: 'items-start' }">
                            <template #apprise>
                                <UForm :state="state" class="flex flex-col gap-4">
                                    <UFormField :label="$t('common.name')" name="name">
                                        <UInput v-model="state.name" class="w-full" />
                                    </UFormField>
                                    <NotificationAppriseForm v-model:service-url="state.serviceUrl" />
                                </UForm>
                            </template>

                            <template #gotify>
                                <UForm :state="state" class="flex flex-col gap-4">
                                    <UFormField :label="$t('common.name')" name="name">
                                        <UInput v-model="state.name" class="w-full" />
                                    </UFormField>
                                    <div class="flex flex-row gap-2">
                                        <UFormField :label="$t('common.host')" name="host" class="grow">
                                            <UInput v-model="state.host" class="w-full" @update:model-value="autoPort" />
                                        </UFormField>
                                        <UFormField :label="$t('common.port')" name="port">
                                            <UInput v-model="state.port" class="w-full" type="number" />
                                        </UFormField>
                                    </div>
                                    <UFormField :label="$t('settings.notifications.appToken')" name="appToken">
                                        <UInput v-model="state.appToken" class="w-full" type="password" />
                                    </UFormField>
                                </UForm>
                            </template>

                            <template #discord>
                                <UForm :state="state" class="flex flex-col gap-4">
                                    <UFormField :label="$t('common.name')" name="name">
                                        <UInput v-model="state.name" class="w-full" />
                                    </UFormField>
                                    <UFormField :label="$t('settings.notifications.webhookId')" name="webhookId">
                                        <UInput v-model="state.webhookId" class="w-full" />
                                    </UFormField>
                                    <UFormField :label="$t('settings.notifications.webhookToken')" name="webhookToken">
                                        <UInput v-model="state.webhookToken" class="w-full" />
                                    </UFormField>
                                </UForm>
                            </template>

                            <template #ntfysh>
                                <UForm :state="state" class="flex flex-col gap-4">
                                    <UFormField :label="$t('common.name')" name="name">
                                        <UInput v-model="state.name" class="w-full" />
                                    </UFormField>
                                    <div class="flex flex-row gap-2">
                                        <UFormField :label="$t('common.host')" name="host" class="grow">
                                            <UInput v-model="state.host" class="w-full" @update:model-value="autoPort" />
                                        </UFormField>
                                        <UFormField :label="$t('common.port')" name="port">
                                            <UInput v-model="state.port" class="w-full" type="number" />
                                        </UFormField>
                                    </div>
                                    <div class="flex flex-row gap-2">
                                        <UFormField :label="$t('common.username')" name="user" class="grow">
                                            <UInput v-model="state.user as string | undefined" class="w-full" />
                                        </UFormField>
                                        <UFormField :label="$t('common.password')" name="password" class="grow">
                                            <UInput v-model="state.password as string | undefined" class="w-full" type="password" />
                                        </UFormField>
                                    </div>
                                    <UFormField :label="$t('common.topic')" name="topic">
                                        <UInput v-model="state.topic" class="w-full" />
                                    </UFormField>
                                </UForm>
                            </template>

                            <template #telegram>
                                <UForm :state="state" class="flex flex-col gap-4">
                                    <UFormField :label="$t('common.name')" name="name">
                                        <UInput v-model="state.name" class="w-full" />
                                    </UFormField>
                                    <UFormField :label="$t('settings.notifications.chatId')" name="chatId">
                                        <UInput v-model="state.chatId" class="w-full" />
                                    </UFormField>
                                    <UFormField :label="$t('common.token')" name="token">
                                        <UInput v-model="state.token" class="w-full" />
                                    </UFormField>
                                </UForm>
                            </template>
                        </UTabs>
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
                            <UButton :label="$t('common.add')" loading-auto icon="i-lucide-plus" @click="createExtension" />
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
    ServicesNotificationsPutExtensionRequestAppriseServiceUrl,
    ServicesNotificationsPutExtensionRequestGotify,
    ServicesNotificationsPutExtensionRequestDiscord,
    ServicesNotificationsPutExtensionRequestNtfySh,
    ServicesNotificationsPutExtensionRequestTelegram,
    PutNotificationsExtensionsAppriseResponses,
    PutNotificationsExtensionsGotifyResponses,
    PutNotificationsExtensionsDiscordResponses,
    PutNotificationsExtensionsNtfyshResponses,
    PutNotificationsExtensionsTelegramResponses,
} from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';
import Notifications = ApiKeys.Notifications;

const { t } = useI18n();
const toast = useToast();

const open = ref(false);
const active = ref<string>('apprise');
const items = [
    { label: 'Apprise', slot: 'apprise' },
    { label: 'Gotify', slot: 'gotify' },
    { label: 'Discord', slot: 'discord' },
    { label: 'ntfy.sh', slot: 'ntfysh' },
    { label: 'Telegram', slot: 'telegram' },
];

const { data: extensions } = useTranga<GetNotificationsExtensionsResponse>('/notifications/extensions', { key: Notifications.Extensions });

const state = ref<
    Partial<
        ServicesNotificationsPutExtensionRequestAppriseServiceUrl &
            ServicesNotificationsPutExtensionRequestGotify &
            ServicesNotificationsPutExtensionRequestDiscord &
            ServicesNotificationsPutExtensionRequestNtfySh &
            ServicesNotificationsPutExtensionRequestTelegram
    >
>({});

const autoPort = () => {
    if (state.value.host?.startsWith('https:') && !state.value.port) state.value.port = 443;
    else if (state.value.host?.startsWith('http:') && !state.value.port) state.value.port = 80;
};

const createExtension = async () => {
    let result:
        | (
              | PutNotificationsExtensionsAppriseResponses
              | PutNotificationsExtensionsGotifyResponses
              | PutNotificationsExtensionsDiscordResponses
              | PutNotificationsExtensionsNtfyshResponses
              | PutNotificationsExtensionsTelegramResponses
          )
        | undefined = undefined;
    try {
        switch (active.value) {
            case 'apprise':
                result = await useNuxtApp().$tranga<PutNotificationsExtensionsAppriseResponses>('/notifications/extensions/apprise', {
                    method: 'put',
                    body: state.value,
                });
                break;
            case 'gotify':
                result = await useNuxtApp().$tranga<PutNotificationsExtensionsGotifyResponses>('/notifications/extensions/gotify', {
                    method: 'put',
                    body: state.value,
                });
                break;
            case 'discord':
                result = await useNuxtApp().$tranga<PutNotificationsExtensionsDiscordResponses>('/notifications/extensions/discord', {
                    method: 'put',
                    body: state.value,
                });
                break;
            case 'ntfysh':
                result = await useNuxtApp().$tranga<PutNotificationsExtensionsNtfyshResponses>('/notifications/extensions/ntfysh', {
                    method: 'put',
                    body: state.value,
                });
                break;
            case 'telegram':
                result = await useNuxtApp().$tranga<PutNotificationsExtensionsTelegramResponses>('/notifications/extensions/telegram', {
                    method: 'put',
                    body: state.value,
                });
                break;
        }
    } catch {
        // $tranga throws on error responses, e.g. when the test notification could not be sent.
    }
    if (!result) {
        toast.add({ title: t('settings.notifications.toast.addFailed'), color: 'error' });
        return;
    }

    await refreshNuxtData(ApiKeys.Notifications.Extensions);
    toast.add({ title: t('settings.notifications.toast.added'), color: 'success' });
    state.value = {};
    open.value = false;
};
</script>
