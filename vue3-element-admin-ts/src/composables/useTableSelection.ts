import { computed, ref } from "vue";

type SelectableId = string | number;
type SelectableRecord<TId extends SelectableId = SelectableId> = {
  id?: TId | null;
};

/**
 * 统一表格选中状态管理。
 *
 * 适用于多数后台列表页的 `el-table @selection-change` 逻辑，
 * 让页面不再重复维护 `ids`、`selectIds` 和手写 map/filter。
 */
export function useTableSelection<
  TRow extends SelectableRecord<TId>,
  TId extends SelectableId = SelectableId,
>() {
  const selectedIds = ref<TId[]>([]);

  function handleSelectionChange(selection: TRow[]) {
    selectedIds.value = selection
      .map((item) => item.id)
      .filter((id): id is TId => id !== undefined && id !== null);
  }

  function clearSelection() {
    selectedIds.value = [];
  }

  const selectedCount = computed(() => selectedIds.value.length);
  const hasSelection = computed(() => selectedIds.value.length > 0);

  return {
    selectedIds,
    selectedCount,
    hasSelection,
    handleSelectionChange,
    clearSelection,
  };
}
