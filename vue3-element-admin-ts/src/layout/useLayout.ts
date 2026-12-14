import defaultSettings from "@/settings";
import { DeviceEnum } from "@/enums/settings/device.enum";
import { LayoutMode } from "@/enums/settings/layout.enum";
import { useAppStore, usePermissionStore, useSettingsStore } from "@/store";

const WIDTH_DESKTOP = 992;

export function useLayoutFrame() {
  const appStore = useAppStore();
  const settingsStore = useSettingsStore();
  const permissionStore = usePermissionStore();
  const width = useWindowSize().width;
  const route = useRoute();

  const isMobile = computed(() => appStore.device === DeviceEnum.MOBILE);
  const isSidebarOpen = computed(() => appStore.sidebar.opened);
  const isShowTagsView = computed(() => settingsStore.tagsView);
  const showSettings = computed(() => defaultSettings.showSettings);
  const sidebarLogo = computed(() => settingsStore.sidebarLogo);
  const topLevelRoutes = computed(() => permissionStore.routes);
  const mixedLayoutSideRoutes = computed(() => permissionStore.mixedLayoutLeftRoutes);
  const effectiveLayout = computed(() =>
    appStore.device === DeviceEnum.MOBILE ? LayoutMode.LEFT : settingsStore.layout
  );

  watchEffect(() => {
    const isDesktop = width.value >= WIDTH_DESKTOP;
    appStore.toggleDevice(isDesktop ? DeviceEnum.DESKTOP : DeviceEnum.MOBILE);

    if (isDesktop) {
      appStore.openSideBar();
      return;
    }

    appStore.closeSideBar();
  });

  watch(
    () => [route.fullPath, effectiveLayout.value, permissionStore.isRoutesLoaded] as const,
    () => {
      if (isMobile.value && isSidebarOpen.value) {
        appStore.closeSideBar();
      }

      if (!permissionStore.isRoutesLoaded) {
        return;
      }

      if (effectiveLayout.value === LayoutMode.MIX) {
        permissionStore.syncMixedLayoutMenusByRoute(route);
        return;
      }

      permissionStore.clearMixedLayoutState();
    },
    { immediate: true }
  );

  function handleCloseSidebar() {
    appStore.closeSideBar();
  }

  return {
    appStore,
    settingsStore,
    permissionStore,
    route,
    isMobile,
    isSidebarOpen,
    isShowTagsView,
    showSettings,
    sidebarLogo,
    topLevelRoutes,
    mixedLayoutSideRoutes,
    effectiveLayout,
    handleCloseSidebar,
  };
}
