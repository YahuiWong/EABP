import { computed } from "vue";

import { DeviceEnum } from "@/enums/settings/device.enum";
import { useAppStore } from "@/store/modules/app.store";

/**
 * 为 dialog / drawer 提供统一的桌面端与移动端尺寸策略。
 */
export function useResponsiveDialogSize(desktopSize: string = "600px", mobileSize: string = "90%") {
  const appStore = useAppStore();

  const dialogSize = computed(() => (
    appStore.device === DeviceEnum.DESKTOP ? desktopSize : mobileSize
  ));

  return {
    dialogSize,
  };
}
