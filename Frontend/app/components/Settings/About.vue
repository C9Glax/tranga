<template>
    <UPageList>
        <UTable :data="rows" :columns="columns" class="w-full">
            <template v-for="key in linkedColumns" #[`${key}-cell`]="{ row }" :key="key">
                <ULink
                    v-if="row.original[key].url"
                    :to="row.original[key].url"
                    target="_blank"
                    class="text-primary hover:underline"
                    :class="{ 'font-mono': key === 'commit' }">
                    {{ row.original[key].value }}
                </ULink>
                <span v-else>{{ row.original[key].value }}</span>
            </template>
        </UTable>
    </UPageList>
</template>

<script setup lang="ts">
import type {
    ServicesMangaDependencyVersion,
    ServicesMangaGitInfoResponse,
    ServicesTasksGitInfoResponse,
    ServicesNotificationsDependencyVersion,
    ServicesNotificationsGitInfoResponse,
    ServicesLibrariesGitInfoResponse,
    ServicesAuthGitInfoResponse,
} from '~/api/tranga';
import type { TableColumn } from '@nuxt/ui/components/Table.vue';
import { ApiKeys } from '~/composables/ApiKeys';

const { t } = useI18n();
const config = useRuntimeConfig();

const { data: manga } = useTranga<ServicesMangaGitInfoResponse>('/mangas/gitinfo', { key: ApiKeys.GitInfo.Manga });
const { data: tasks } = useTranga<ServicesTasksGitInfoResponse>('/tasks/gitinfo', { key: ApiKeys.GitInfo.Tasks });
const { data: notifications } = useTranga<ServicesNotificationsGitInfoResponse>('/notifications/gitinfo', {
    key: ApiKeys.GitInfo.Notifications,
});
const { data: libraries } = useTranga<ServicesLibrariesGitInfoResponse>('/libraries/gitinfo', { key: ApiKeys.GitInfo.Libraries });
const { data: auth } = useTranga<ServicesAuthGitInfoResponse>('/auth/gitinfo', { key: ApiKeys.GitInfo.Auth });
const { data: mangaDependencies } = useTranga<ServicesMangaDependencyVersion[]>('/mangas/dependencies', {
    key: ApiKeys.Dependencies.Manga,
});
const { data: notificationDependencies } = useTranga<ServicesNotificationsDependencyVersion[]>('/notifications/dependencies', {
    key: ApiKeys.Dependencies.Notifications,
});

type Cell = { value: string; url?: string };
type Row = { service: string; version: Cell; commit: Cell; branch: Cell };

const repository = 'https://github.com/C9Glax/tranga';
const linkedColumns = ['version', 'commit', 'branch'] as const;

// '…' (not loaded yet) and 'unknown' (built without git, server not reachable) have nothing to link to
const cell = (value: string, url: (value: string) => string): Cell => ({
    value,
    url: value === '…' || value === 'unknown' ? undefined : url(value),
});

const serviceRow = (service: string, image: string, gitInfo: { version: string; commit: string; branch: string } | undefined): Row => ({
    service,
    version: cell(gitInfo?.version ?? '…', () => `${repository}/pkgs/container/tranga-${image}`),
    commit: cell(gitInfo?.commit ?? '…', (commit) => `${repository}/commit/${commit}`),
    branch: cell(gitInfo?.branch ?? '…', (branch) => `${repository}/tree/${branch}`),
});

// Third-party servers have no commit or branch, their version links to the release notes.
const dependencyRow = (
    service: string,
    dependencies: { name: string; version: string | null }[] | undefined,
    releaseNotes: (version: string) => string,
): Row => ({
    service,
    version: cell(dependencies ? (dependencies.find((d) => d.name === service)?.version ?? 'unknown') : '…', releaseNotes),
    commit: { value: '' },
    branch: { value: '' },
});

const rows = computed<Row[]>(() => [
    serviceRow('Frontend', 'frontend', {
        version: config.public.appVersion,
        commit: config.public.appCommit,
        branch: config.public.appBranch,
    }),
    serviceRow('Manga', 'services_manga', manga.value),
    serviceRow('Tasks', 'services_tasks', tasks.value),
    serviceRow('Notifications', 'services_notifications', notifications.value),
    serviceRow('Libraries', 'services_libraries', libraries.value),
    serviceRow('Auth', 'services_auth', auth.value),
    dependencyRow('PostgreSQL', mangaDependencies.value, (version) => `https://www.postgresql.org/docs/release/${version}/`),
    dependencyRow('RabbitMQ', mangaDependencies.value, (version) => `https://github.com/rabbitmq/rabbitmq-server/releases/tag/v${version}`),
    dependencyRow('Apprise', notificationDependencies.value, (version) => `https://github.com/caronc/apprise/releases/tag/v${version}`),
]);

const columns = computed((): TableColumn<Row>[] => [
    { accessorKey: 'service', header: t('settings.about.service') },
    { accessorKey: 'version', header: t('settings.about.version') },
    { accessorKey: 'commit', header: t('settings.about.commit') },
    { accessorKey: 'branch', header: t('settings.about.branch') },
]);
</script>
