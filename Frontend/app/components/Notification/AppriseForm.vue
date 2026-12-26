<template>
    <div class="flex flex-col gap-4 lg:flex-row-reverse lg:items-start">
        <UContentToc
            :links="sections"
            highlight
            class="top-0 mx-0 px-0 sm:mx-0 sm:px-0 lg:w-48 lg:shrink-0"
            :ui="{ container: 'pt-0 sm:pt-0 lg:py-0' }"
            @move="scrollToSection" />

        <UForm :state="{ name, serviceUrl }" class="flex min-w-0 flex-1 flex-col gap-6">
            <!-- The ids are on the sections, not the headings: a section counts as long as any part of it is on screen. -->
            <section id="notification-name" class="flex flex-col gap-2">
                <h3 class="font-semibold">{{ $t('common.name') }}</h3>
                <UInput v-model="name" :aria-label="$t('common.name')" class="w-full" />
            </section>

            <section id="notification-service" class="flex flex-col gap-2">
                <h3 class="font-semibold">{{ $t('settings.notifications.service') }}</h3>
                <USelectMenu
                    v-model="selected"
                    :items="items"
                    value-key="value"
                    :aria-label="$t('settings.notifications.service')"
                    class="w-full" />
                <p v-if="error" class="text-sm text-muted">{{ $t('settings.notifications.servicesUnavailable') }}</p>
            </section>

            <section id="notification-parameters" class="flex flex-col gap-4">
                <h3 class="font-semibold">{{ $t('settings.notifications.parameters') }}</h3>

                <UFormField v-if="!service" :label="$t('settings.notifications.serviceUrl')" name="serviceUrl">
                    <UInput v-model="customUrl" class="w-full" />
                </UFormField>

                <template v-else>
                    <UFormField v-if="service.schemas.length > 1" :label="$t('settings.notifications.protocol')">
                        <USelect v-model="schema" :items="service.schemas" class="w-full" />
                    </UFormField>
                    <UFormField
                        v-for="field in service.fields"
                        :key="`${service.name}.${field.key}`"
                        :label="field.name"
                        :required="isRequired(field.key)"
                        :help="field.listDelimiter ? $t('settings.notifications.listHelp') : undefined">
                        <USelect v-if="field.choices" v-model="values[field.key]" :items="field.choices" class="w-full" />
                        <UInput
                            v-else
                            v-model="values[field.key]"
                            :type="field.secret ? 'password' : 'text'"
                            :autocomplete="field.secret ? 'new-password' : 'off'"
                            :placeholder="field.hint ?? undefined"
                            class="w-full" />
                    </UFormField>
                    <p v-if="!serviceUrl" class="text-sm text-muted">{{ $t('settings.notifications.incomplete') }}</p>
                    <ULink v-if="service.setupUrl" :to="service.setupUrl" target="_blank" class="self-start text-sm underline">
                        {{ $t('settings.notifications.setupGuide') }}
                    </ULink>
                </template>
            </section>
        </UForm>
    </div>
</template>

<script setup lang="ts">
import type { GetNotificationsExtensionsAppriseServicesResponse } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';

const name = defineModel<string>('name');
/** The Apprise URL, either typed in or put together from the fields of the selected service. */
const serviceUrl = defineModel<string>('serviceUrl');

const { t } = useI18n();
const { data: services, error } = useTranga<GetNotificationsExtensionsAppriseServicesResponse>(
    '/notifications/extensions/apprise/services',
    { key: ApiKeys.Notifications.AppriseServices },
);

/** The entries of the table of contents, their ids are those of the sections. */
const sections = computed(() => [
    { id: 'notification-name', text: t('common.name'), depth: 2 },
    { id: 'notification-service', text: t('settings.notifications.service'), depth: 2 },
    { id: 'notification-parameters', text: t('settings.notifications.parameters'), depth: 2 },
]);
// ContentToc scrolls the window, but here the page scrolls inside the dashboard panel.
const scrollToSection = (id: string) => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth' });
// ContentToc only looks for its targets when Nuxt has finished showing a page, this form appears later than that.
const nuxtApp = useNuxtApp();
onMounted(() => nuxtApp.callHook('page:transition:finish'));

const custom = '_custom';
const selected = ref(custom);
const items = computed(() => [
    { label: t('settings.notifications.customUrl'), value: custom },
    ...(services.value ?? []).map((s) => ({ label: s.name, value: s.name })),
]);
const service = computed(() => services.value?.find((s) => s.name === selected.value));

const customUrl = ref('');
const schema = ref('');
const values = ref<Record<string, string>>({});
watch(service, (next) => {
    schema.value = next?.schemas[0] ?? '';
    values.value = {};
});

const isRequired = (key: string) => !!service.value && isAppriseFieldRequired(service.value, key);

watchEffect(() => {
    serviceUrl.value = service.value ? (buildAppriseUrl(service.value, schema.value, values.value) ?? '') : customUrl.value;
});
</script>
