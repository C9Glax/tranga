<template>
    <div class="flex flex-col gap-4">
        <UFormField
            :label="$t('settings.notifications.service')"
            :help="error ? $t('settings.notifications.servicesUnavailable') : undefined">
            <USelectMenu v-model="selected" :items="items" value-key="value" class="w-full" />
        </UFormField>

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
    </div>
</template>

<script setup lang="ts">
import type { GetNotificationsExtensionsAppriseServicesResponse } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';

/** The Apprise URL, either typed in or put together from the fields of the selected service. */
const serviceUrl = defineModel<string>('serviceUrl');

const { t } = useI18n();
const { data: services, error } = useTranga<GetNotificationsExtensionsAppriseServicesResponse>(
    '/notifications/extensions/apprise/services',
    { key: ApiKeys.Notifications.AppriseServices },
);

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
