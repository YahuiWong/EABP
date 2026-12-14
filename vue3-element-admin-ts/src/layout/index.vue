<template>
  <component :is="currentLayoutComponent" />
</template>

<script setup lang="ts">
import { DeviceEnum } from "@/enums/settings/device.enum";
import { LayoutMode } from "@/enums/settings/layout.enum";
import { useAppStore, useSettingsStore } from "@/store";
import LeftLayout from "./LeftLayout.vue";
import MixLayout from "./MixLayout.vue";
import TopLayout from "./TopLayout.vue";

const route = useRoute();
const appStore = useAppStore();
const settingsStore = useSettingsStore();

const currentLayoutComponent = computed(() => {
  const overrideLayout = route.meta?.layout as LayoutMode | undefined;
  const selectedLayout = overrideLayout ?? settingsStore.layout;
  const effectiveLayout =
    appStore.device === DeviceEnum.MOBILE ? LayoutMode.LEFT : selectedLayout;

  switch (effectiveLayout) {
    case LayoutMode.TOP:
      return TopLayout;
    case LayoutMode.MIX:
      return MixLayout;
    default:
      return LeftLayout;
  }
});
</script>
