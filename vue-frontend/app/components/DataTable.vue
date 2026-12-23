<script setup lang="ts" generic="TData, TValue">
import type { ColumnDef, Row, SortingState } from '@tanstack/vue-table'
import type { TableColumn } from '@nuxt/ui'

const {
  columns,
  showNew,
  showSearch = true,
  newLink,
  data,
  rowClickHandler = null,
} = defineProps<{
  columns: ColumnDef<TData, TValue>[],
  showNew: boolean,
  showSearch?: boolean | undefined,
  newLink: string,
  data: TData[],
  rowClickHandler?: (row: Row<TData>) => void,
}>()

const sorting = ref<SortingState>([]);
const globalFilter = ref('');
</script>

<template>
  <div class="space-y-4">
    <div class="flex flex-wrap justify-between gap-4">
      <UInput v-if="showSearch" id="search" v-model="globalFilter" type="text" placeholder="Search..."
        icon="i-lucide-search" class="flex-grow max-w-sm" />
      <div v-else />
      <UButton v-if="showNew" :to="newLink" icon="i-lucide-plus" label="New" />
    </div>
    <div class="border border-default rounded-md overflow-hidden">
      <UTable
        v-model:sorting="sorting"
        v-model:global-filter="globalFilter"
        :data="data"
        :columns="columns as TableColumn<TData>[]"
        :global-filter-options="{ globalFilterFn: 'includesString' }"
        empty="No results."
        :ui="rowClickHandler ? { tr: 'cursor-pointer' } : undefined"
        @select="(_event, row) => rowClickHandler?.(row)"
      />
    </div>
  </div>
</template>
