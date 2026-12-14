<template>
  <div :class="sidebarClass">
    <SidebarLogo v-if="showSidebarLogo" :collapse="isSidebarCollapsed" />
    <el-scrollbar>
      <SidebarMenu :data="menuData" base-path="" :menu-mode="resolvedMenuMode" />
    </el-scrollbar>
  </div>
</template>

<script setup lang="ts">
import type { PropType } from "vue";
import type { RouteRecordRaw } from "vue-router";
import { useSettingsStore, usePermissionStore, useAppStore } from "@/store";

const props = defineProps({
  data: {
    type: Array as PropType<RouteRecordRaw[]>,
    default: undefined,
  },
  menuMode: {
    type: String as PropType<"vertical" | "horizontal">,
    default: "vertical",
  },
  showLogo: {
    type: Boolean,
    default: true,
  },
});

const appStore = useAppStore();
const settingsStore = useSettingsStore();
const permissionStore = usePermissionStore();

const showSidebarLogo = computed(() => props.showLogo && settingsStore.sidebarLogo);
const menuData = computed(() => props.data ?? permissionStore.routes);
const resolvedMenuMode = computed(() => props.menuMode);
const isHorizontal = computed(() => props.menuMode === "horizontal");
const sidebarClass = computed(() => ({
  "has-logo": showSidebarLogo.value,
  "is-horizontal": isHorizontal.value,
}));

const isSidebarCollapsed = computed(() => !isHorizontal.value && !appStore.sidebar.opened);
</script>

<style lang="scss" scoped>
.has-logo {
  .el-scrollbar {
    height: calc(100vh - $navbar-height);
  }
}

.is-horizontal {
  display: flex;
  align-items: center;
  width: 100%;
  height: $navbar-height;

  .el-scrollbar {
    flex: 1;
    height: $navbar-height;
  }

  :deep(.el-scrollbar__view) {
    display: flex;
    min-width: 0;
  }
}
</style>
