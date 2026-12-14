<template>
  <div class="layout-top">
    <header class="layout-top__header">
      <SidebarLogo v-if="sidebarLogo" :collapse="false" class="layout-top__logo" />
      <Sidebar
        class="layout-top__menu"
        :data="topLevelRoutes"
        menu-mode="horizontal"
        :show-logo="false"
      />
      <NavbarRight class="layout-top__actions" />
    </header>

    <main class="layout-top__main">
      <TagsView v-if="isShowTagsView" />
      <AppMain />
      <Settings v-if="showSettings" />
      <el-backtop target=".app-main">
        <div class="i-svg:backtop h-6 w-6" />
      </el-backtop>
    </main>
  </div>
</template>

<script setup lang="ts">
import Sidebar from "./components/Sidebar/index.vue";
import SidebarLogo from "./components/Sidebar/components/SidebarLogo.vue";
import NavbarRight from "./components/NavBar/components/NavbarRight.vue";
import { useLayoutFrame } from "./useLayout";

const { isShowTagsView, showSettings, sidebarLogo, topLevelRoutes } = useLayoutFrame();
</script>

<style lang="scss" scoped>
.layout-top {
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

  &__menu {
    flex: 1;
    min-width: 0;
    height: 100%;
  }

  &__actions {
    flex-shrink: 0;
    padding-right: 8px;
  }

  &__main {
    flex: 1;
    min-height: 0;
    overflow-y: auto;
  }
}
</style>
