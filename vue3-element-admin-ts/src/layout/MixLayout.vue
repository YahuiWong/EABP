<template>
  <div class="layout-mix" :class="{ hideSidebar: !isSidebarOpen }">
    <header class="layout-mix__header">
      <SidebarLogo v-if="sidebarLogo" :collapse="false" class="layout-mix__logo" />
      <Hamburger :is-active="isSidebarOpen" class="layout-mix__toggle" @toggle-click="toggleSideBar" />
      <Sidebar
        class="layout-mix__top-menu"
        :data="topLevelRoutes"
        menu-mode="horizontal"
        :show-logo="false"
      />
      <NavbarRight class="layout-mix__actions" />
    </header>

    <div class="layout-mix__content">
      <aside class="layout-mix__side">
        <Sidebar :data="mixedLayoutSideRoutes" :show-logo="false" />
      </aside>

      <main class="layout-mix__main">
        <TagsView v-if="isShowTagsView" />
        <AppMain />
        <Settings v-if="showSettings" />
        <el-backtop target=".app-main">
          <div class="i-svg:backtop h-6 w-6" />
        </el-backtop>
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import Sidebar from "./components/Sidebar/index.vue";
import SidebarLogo from "./components/Sidebar/components/SidebarLogo.vue";
import NavbarRight from "./components/NavBar/components/NavbarRight.vue";
import { useLayoutFrame } from "./useLayout";

const {
  appStore,
  isShowTagsView,
  isSidebarOpen,
  showSettings,
  sidebarLogo,
  topLevelRoutes,
  mixedLayoutSideRoutes,
} = useLayoutFrame();

function toggleSideBar() {
  appStore.toggleSidebar();
}
</script>

<style lang="scss" scoped>
.layout-mix {
  display: flex;
  flex-direction: column;
  width: 100%;
  height: 100%;

  &__header {
    display: flex;
    align-items: center;
    height: $navbar-height;
    background-color: $menu-background;
    border-bottom: 1px solid var(--el-border-color-light);
  }

  &__logo {
    flex-shrink: 0;
    width: $sidebar-width;
  }

  &__toggle {
    flex-shrink: 0;
  }

  &__top-menu {
    flex: 1;
    min-width: 0;
    height: 100%;
  }

  &__actions {
    flex-shrink: 0;
    padding-right: 8px;
  }

  &__content {
    display: flex;
    flex: 1;
    min-height: 0;
  }

  &__side {
    width: $sidebar-width;
    overflow: hidden;
    background-color: $menu-background;
    border-right: 1px solid var(--el-border-color-light);
    transition: width 0.28s ease;
  }

  &__main {
    flex: 1;
    min-width: 0;
    overflow-y: auto;
  }

  &.hideSidebar {
    .layout-mix__side {
      width: $sidebar-width-collapsed;
    }
  }
}
</style>
