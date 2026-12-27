<template>
    <UTable :data="sorted" :columns="columns" :loading="loading && !workers" class="w-full">
        <template #workerId-cell="{ row }">
            <UTooltip :text="row.original.workerId">
                <UBadge
                    :label="row.original.workerId.slice(row.original.workerId.length - 8, row.original.workerId.length)"
                    variant="subtle"
                    color="neutral"
                    class="font-mono" />
            </UTooltip>
        </template>

        <template #status-cell="{ row }">
            <UBadge
                :label="$t(`workers.status.${row.original.status}`)"
                :color="workerStatusBadgeColor(row.original.status)"
                variant="subtle" />
        </template>

        <template #currentTask-cell="{ row }">
            <!-- The negative margin covers the padding of the table cell, so all of it can be clicked. -->
            <div
                v-if="row.original.currentTaskId"
                class="flex gap-2 items-center justify-between -m-4 p-4 cursor-pointer"
                @click="openTask($event, row.original.currentTaskId)">
                <div class="flex gap-1 items-center flex-wrap">
                    <UTooltip :text="row.original.currentTaskId">
                        <UBadge
                            :icon="
                                currentTask(row.original)?.taskType === 'PeriodicTask'
                                    ? 'i-lucide-repeat'
                                    : 'i-lucide-line-dot-right-horizontal'
                            "
                            :label="
                                currentTask(row.original)
                                    ? taskTypeLabel(currentTask(row.original)!.taskTypeName)
                                    : $t('workers.unknownTask')
                            "
                            variant="subtle"
                            color="neutral" />
                    </UTooltip>
                    <TasksMangaCell v-if="currentTaskManga(row.original)" :manga="currentTaskManga(row.original)!" />
                    <TasksChapterCell v-if="currentTaskChapter(row.original)" :chapter="currentTaskChapter(row.original)!" />
                </div>
                <UButton
                    :to="`/tasks/${row.original.currentTaskId}`"
                    :aria-label="$t('workers.openTaskLog')"
                    :title="$t('workers.openTaskLog')"
                    icon="i-lucide-scroll-text"
                    color="neutral"
                    variant="outline"
                    square />
            </div>
            <span v-else class="text-dimmed">-</span>
        </template>

        <template #startedAt-cell="{ row }">
            <TrangaTime :model-value="row.original.startedAt" relative />
        </template>

        <template #lastHeartbeat-cell="{ row }">
            <TrangaTime :model-value="row.original.lastHeartbeat" relative />
        </template>

        <template #loading><TrangaTableLoading /></template>
        <template #empty>
            <UEmpty icon="i-lucide-cpu" :title="$t('workers.empty.title')" :description="$t('workers.empty.description')" variant="naked" />
        </template>
    </UTable>
</template>

<script setup lang="ts">
import type { ServicesTasksWorker, ServicesTasksTask } from '~/api/tranga';
import type { TableColumn } from '@nuxt/ui/components/Table.vue';

const props = defineProps<{ workers?: ServicesTasksWorker[]; tasks?: ServicesTasksTask[]; loading?: boolean }>();

const { t } = useI18n();

const currentTask = (worker: ServicesTasksWorker): ServicesTasksTask | undefined =>
    (props.tasks ?? []).find((t) => t.taskId === worker.currentTaskId);

const currentTaskManga = (worker: ServicesTasksWorker) => {
    const task = currentTask(worker);
    return task && 'manga' in task ? task.manga : undefined;
};

const currentTaskChapter = (worker: ServicesTasksWorker) => {
    const task = currentTask(worker);
    return task && 'chapter' in task ? task.chapter : undefined;
};

// Links in the cell (the manga, the log button) keep their own target.
const openTask = (event: MouseEvent, taskId: string) => {
    if (!(event.target as Element).closest('a, button')) navigateTo(`/tasks/${taskId}`);
};

const statusOrder: Record<ServicesTasksWorker['status'], number> = { Busy: 0, Retiring: 1, Idle: 2 };

const sorted = computed((): ServicesTasksWorker[] =>
    [...(props.workers ?? [])].sort((w1, w2) => statusOrder[w1.status] - statusOrder[w2.status]),
);

const columns = computed((): TableColumn<ServicesTasksWorker>[] => [
    { accessorKey: 'workerId', header: t('workers.columns.worker') },
    { accessorKey: 'status', header: t('workers.columns.status') },
    { accessorKey: 'currentTask', header: t('workers.columns.currentTask') },
    { accessorKey: 'startedAt', header: t('workers.columns.startedAt') },
    { accessorKey: 'lastHeartbeat', header: t('workers.columns.lastHeartbeat') },
]);
</script>
