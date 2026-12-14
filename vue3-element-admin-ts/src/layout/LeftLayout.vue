<template>
  <div class="layout-left" :class="layoutClass">
    <div v-if="isMobile && isSidebarOpen" class="layout-left__overlay" @click="handleCloseSidebar" />

    <Sidebar class="layout-left__sidebar" />

    <div class="layout-left__main">
      <NavBar />
      <TagsView v-if="isShowTagsView" />
      <AppMain />
      <Settings v-if="showSettings" />
      <el-backtop target=".app-main">
        <div class="i-svg:backtop h-6 w-6" />
      </el-backtop>
    </div>
  </div>
</template>

<script setup lang="ts">
import NavBar from "./components/NavBar/index.vue";
import { useLayoutFrame } from "./useLayout";

const { isMobile, isSidebarOpen, isShowTagsView, handleCloseSidebar, appStore, showSettings } =
  useLayoutFrame();

const layoutClass = computed(() => ({
  hideSidebar: !appStore.sidebar.opened,
  openSidebar: appStore.sidebar.opened,
  mobile: isMobile.value,
}));
</script>

<style lang="scss" scoped>
.layout-left {
  width: 100%;
  height: 100%;

  &__overlay {
    position: fixed;
    inset: 0;
    z-index: 998;
    background-color: rgb(0 0 0 / 30%);
  }

  &__sidebar {
    position: fixed;
    top: 0;
    bottom: 0;
    left: 0;
    z-index: 999;
    width: $sidebar-width;
    background-color: $menu-background;
    transition:
      width 0.28s,
      transform 0.3s ease;

    :deep(.el-menu) {
      border: none;
    }
  }

  &__main {
    position: relative;
    height: 100%;
    margin-left: $sidebar-width;
    overflow-y: auto;
    transition: margin-left 0.28s;
  }

  &.hideSidebar {
    .layout-left__sidebar {
      width: $sidebar-width-collapsed;
    }

    .layout-left__main {
      margin-left: $sidebar-width-collapsed;
    }
  }

  &.mobile {
    .layout-left__main {
      margin-left: 0;
    }
  }

  &.mobile.hideSidebar {
    .layout-left__sidebar {
      width: $sidebar-width;
      pointer-events: none;
      transform: translate3d(-$sidebar-width, 0, 0);
    }
  }
}
</style>
