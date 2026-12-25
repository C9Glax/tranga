<template>
    <TrangaPage rimless>
        <div class="m-4 px-4 flex flex-wrap gap-2" role="group" :aria-label="$t('tasks.filters.presets')">
            <UBadge
                v-for="preset in presetOptions"
                :key="preset.value"
                as="button"
                type="button"
                :label="preset.label"
                :icon="preset.icon"
                :color="preset.color"
                :variant="activePreset === preset.value ? 'solid' : 'subtle'"
                :aria-pressed="activePreset === preset.value"
                size="lg"
                class="rounded-full cursor-pointer"
                @click="togglePreset(preset.value)" />
        </div>
        <div class="w-full h-full p-0 m-0">
            <TasksList ref="listRef" :tasks="tasks" :loading="status !== 'success' && tasks.length === 0">
                <template #expand-header>
                    <UButton
                        v-if="mangaFilter || typeFilter.length || stateFilter.length"
                        :aria-label="$t('tasks.filters.clear')"
                        :title="$t('tasks.filters.clear')"
                        icon="i-lucide-filter-x"
                        color="neutral"
                        variant="ghost"
                        size="xs"
                        @click="clearFilters" />
                </template>
                <template #type-header>
                    <USelectMenu
                        v-model="typeFilter"
                        :items="typeOptions"
                        value-key="value"
                        multiple
                        variant="ghost"
                        trailing-icon="i-lucide-list-filter"
                        class="-mx-2.5 font-semibold"
                        :ui="headerFilterUi(typeFilter.length > 0, 'w-64')">
                        {{ $t('tasks.columns.type') }}
                    </USelectMenu>
                </template>
                <template #state-header>
                    <USelectMenu
                        v-model="stateFilter"
                        :items="stateOptions"
                        value-key="value"
                        multiple
                        variant="ghost"
                        trailing-icon="i-lucide-list-filter"
                        class="-mx-2.5 font-semibold"
                        :ui="headerFilterUi(stateFilter.length > 0, 'w-80')">
                        {{ $t('tasks.columns.state') }}
                    </USelectMenu>
                </template>
                <template #manga-header>
                    <USelectMenu
                        v-model="mangaFilter"
                        :items="mangaOptions"
                        :loading="mangaStatus === 'pending'"
                        value-key="value"
                        variant="ghost"
                        trailing-icon="i-lucide-list-filter"
                        clear
                        class="-mx-2.5 font-semibold"
                        :ui="headerFilterUi(!!mangaFilter, 'w-72')">
                        {{ $t('tasks.columns.manga') }}
                    </USelectMenu>
                </template>
            </TasksList>
        </div>
    </TrangaPage>
</template>

<script setup lang="ts">
import { useInfiniteScroll } from '@vueuse/core';
import type { GetTasksResponse, GetMangasResponse, ServicesTasksTask, ServicesTasksTaskState } from '~/api/tranga';
import { ApiKeys } from '~/composables/ApiKeys';

const { t, locale } = useI18n();
const route = useRoute();
const router = useRouter();

function setQuery(key: string, value: string | undefined) {
    setQueries({ [key]: value });
}

function setQueries(values: Record<string, string | undefined>) {
    const query = Object.fromEntries(Object.entries(route.query).filter((entry) => !(entry[0] in values)));
    for (const [key, value] of Object.entries(values)) if (value) query[key] = value;
    router.replace({ query });
}

const mangaFilter = computed<string | undefined>({
    get: () => (route.query.manga as string) || undefined,
    set: (v) => setQuery('manga', v),
});

const typeFilter = computed<string[]>({
    get: () => (route.query.type ? String(route.query.type).split(',').filter(Boolean) : []),
    set: (v) => setQuery('type', v.length ? v.join(',') : undefined),
});

const stateFilter = computed<ServicesTasksTaskState[]>({
    get: () => (route.query.state ? (String(route.query.state).split(',').filter(Boolean) as ServicesTasksTaskState[]) : []),
    set: (v) => setQuery('state', v.length ? v.join(',') : undefined),
});

const clearFilters = () => setQueries({ manga: undefined, type: undefined, state: undefined });

// The select's `color` only tints its focus ring, so an active header filter is coloured through its slots.
const headerFilterUi = (active: boolean, content: string) => ({
    base: active ? 'text-primary' : '',
    trailingIcon: active ? 'text-primary' : '',
    content,
});

// The full set of concrete Task subtypes (Services.Tasks/Tasks/*.cs) - static rather than derived from
// loaded data, since only a page of tasks is loaded at a time under infinite scroll.
const TASK_TYPE_NAMES = [
    'DownloadChapterTask',
    'GetMangaChaptersTask',
    'MissingChapterScanTask',
    'PeriodicMangaChapterFetcherTask',
    'DbFileCleanupTask',
    'BackfillComicInfoTask',
];
const typeOptions = computed(() =>
    TASK_TYPE_NAMES.map((n) => ({ label: taskTypeLabel(n), value: n })).sort((a, b) => a.label.localeCompare(b.label, locale.value)),
);

const stateOptions = computed((): { label: string; description: string; value: ServicesTasksTaskState }[] =>
    (['Pending', 'Blocked', 'Queued', 'Running', 'Completed', 'Failed'] as ServicesTasksTaskState[]).map((s) => ({
        label: taskStateLabel(s),
        description: taskStateDescription(s),
        value: s,
    })),
);

// Presets combine Type + State filters for common views. Derived from (not stored separately
// from) the type/state query params, so the tags stay in sync however those get set.
type Preset = {
    label: string;
    value: string;
    icon: string;
    color: 'info' | 'error';
    taskTypes: string[];
    taskStates: ServicesTasksTaskState[];
};
const presetOptions = computed((): Preset[] => [
    {
        label: t('tasks.filters.activeDownloads'),
        value: 'active-downloads',
        icon: 'i-lucide-download',
        color: 'info',
        taskTypes: ['DownloadChapterTask'],
        taskStates: ['Queued', 'Pending', 'Running'],
    },
    {
        label: t('tasks.filters.failedTasks'),
        value: 'failed-tasks',
        icon: 'i-lucide-circle-x',
        color: 'error',
        taskTypes: [],
        taskStates: ['Failed'],
    },
]);

function sameSet(a: string[], b: string[]) {
    return a.length === b.length && new Set(a).size === new Set(b).size && a.every((v) => b.includes(v));
}

const activePreset = computed(
    () => presetOptions.value.find((p) => sameSet(p.taskTypes, typeFilter.value) && sameSet(p.taskStates, stateFilter.value))?.value,
);

// Picking the active preset again removes it.
function togglePreset(value: string) {
    const preset = value === activePreset.value ? undefined : presetOptions.value.find((p) => p.value === value);
    setQueries({ type: preset?.taskTypes.join(','), state: preset?.taskStates.join(',') });
}

const LIMIT = 25;
const skip = ref(0);
const tasks = ref<ServicesTasksTask[]>([]);
const hasMore = ref(true);

function buildQuery(overrides: { skip?: number; limit?: number } = {}) {
    const params = new URLSearchParams({
        includeFinished: 'true',
        skip: String(overrides.skip ?? skip.value),
        limit: String(overrides.limit ?? LIMIT),
    });
    if (mangaFilter.value) params.set('mangaId', mangaFilter.value);
    for (const t of typeFilter.value) params.append('taskTypeName', t);
    for (const s of stateFilter.value) params.append('status', s);
    return params;
}

const { data, status } = await useTranga<GetTasksResponse>(() => `/tasks?${buildQuery()}`, { lazy: true });

watch(data, (batch) => {
    const items = batch ?? [];
    tasks.value = skip.value === 0 ? items : [...tasks.value, ...items];
    hasMore.value = items.length >= LIMIT;
});

// Reset back to the first batch whenever a filter changes.
watch([mangaFilter, typeFilter, stateFilter], () => {
    skip.value = 0;
    tasks.value = [];
    hasMore.value = true;
});

const { data: mangas, status: mangaStatus } = await useTranga<GetMangasResponse>('/mangas', { key: ApiKeys.Manga.List, lazy: true });

const mangaOptions = computed(() =>
    (mangas.value ?? [])
        .map((m) => ({ label: m.metadataEntry?.series ?? m.mangaId, value: m.mangaId }))
        .sort((a, b) => a.label.localeCompare(b.label)),
);

const listRef = useTemplateRef('listRef');
onMounted(() => {
    useInfiniteScroll(
        () => listRef.value?.tableRef?.$el,
        () => {
            skip.value += LIMIT;
        },
        { distance: 200, canLoadMore: () => status.value !== 'pending' && hasMore.value },
    );
});

// Refresh the already-loaded rows in place, without disturbing scroll position or the "load more" cursor.
async function refreshLoaded() {
    if (tasks.value.length === 0) return;
    const { $tranga } = useNuxtApp();
    const refreshed = await $tranga<GetTasksResponse>(`/tasks?${buildQuery({ skip: 0, limit: tasks.value.length })}`);
    tasks.value = refreshed ?? [];
}

defineShortcuts({ meta_r: () => refreshLoaded() });

let interval: number;
onMounted(() => {
    interval = setInterval(() => refreshLoaded(), 5000);
});
onUnmounted(() => clearInterval(interval));
</script>
