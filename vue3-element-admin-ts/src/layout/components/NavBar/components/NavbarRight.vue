<template>
  <div :class="['navbar__right', navbarRightClass]">
    <NoticeDropdown />

    <!-- 桌面端显示 -->
    <template v-if="isDesktop">
      <div class="navbar-runtime" data-testid="navbar-runtime-summary">
        <span class="navbar-runtime__dot" :class="`navbar-runtime__dot--${realtimeStatusClass}`" />
        <span class="navbar-runtime__text">{{ realtimeLabel }}</span>
        <span class="navbar-runtime__divider">·</span>
        <span class="navbar-runtime__text">{{ unreadCount }} 未读</span>
      </div>

      <!-- 搜索 -->
      <!-- <MenuSearch /> -->

      <!-- 全屏 -->
      <!-- <Fullscreen /> -->

      <!-- 布局大小 -->
      <SizeSelect />

      <!-- 语言选择 -->
      <!-- <LangSelect /> -->
    </template>

    <!-- 用户头像（个人中心、注销登录等） -->
    <el-dropdown trigger="click">
      <div class="user-profile">
        <img class="user-profile__avatar" :src="userStore.userInfo.avatar" />
        <span class="user-profile__name">{{ userStore.userInfo.username }}</span>
      </div>
      <template #dropdown>
        <el-dropdown-menu>
          <el-dropdown-item @click="handleProfileClick">
            <!-- {{ $t("navbar.profile") }} -->
            profile
          </el-dropdown-item>
          <el-dropdown-item divided @click="logout">
            <!-- {{ $t("navbar.logout") }} -->
            logout
          </el-dropdown-item>
        </el-dropdown-menu>
      </template>
    </el-dropdown>

    <!-- 设置面板 -->
    <div v-if="defaultSettings.showSettings" @click="settingStore.settingsVisible = true">
      <div class="i-svg:setting" />
    </div>
  </div>
</template>
<script setup lang="ts">
import defaultSettings from "@/settings";
import { DeviceEnum } from "@/enums/settings/device.enum";
import { useAppStore, useSettingsStore, useUserStore, useTagsViewStore } from "@/store";
import NoticeDropdown from "./NoticeDropdown.vue";
import { useNotificationInbox } from "@/composables";
import realtimeManager from "@/utils/realtime-manager";

import { SidebarColor, ThemeMode } from "@/enums/settings/theme.enum";
import { resolveRealtimeStatusLabel } from "@/views/dashboard/workbench";

const appStore = useAppStore();
const settingStore = useSettingsStore();
const userStore = useUserStore();
const tagsViewStore = useTagsViewStore();

const route = useRoute();
const router = useRouter();
const isDesktop = computed(() => appStore.device === DeviceEnum.DESKTOP);
const { unreadCount, refresh } = useNotificationInbox(5);
const realtimeReadyState = ref(realtimeManager.getReadyState());

/**
 * 打开个人中心页面
 */
function handleProfileClick() {
  router.push({ name: "Profile" });
}

// 根据主题和侧边栏配色方案选择 navbar 右侧的样式类
const navbarRightClass = computed(() => {
  // 如果暗黑主题
  if (settingStore.theme === ThemeMode.DARK) {
    return "navbar__right--white";
  }

  if (
    (settingStore.layout === "top" || settingStore.layout === "mix") &&
    settingStore.sidebarColorScheme === SidebarColor.CLASSIC_BLUE
  ) {
    return "navbar__right--white";
  }

  return "navbar__right--dark";
});

const realtimeLabel = computed(() => resolveRealtimeStatusLabel(realtimeReadyState.value));
const realtimeStatusClass = computed(() => {
  if (realtimeReadyState.value === WebSocket.OPEN) {
    return "connected";
  }
  if (realtimeReadyState.value === WebSocket.CONNECTING) {
    return "connecting";
  }
  return "disconnected";
});

const handleRealtimeSystem = () => {
  realtimeReadyState.value = realtimeManager.getReadyState();
};

const handleRealtimeNotice = () => {
  void refresh();
};

/**
 * 注销登录
 */
function logout() {
  ElMessageBox.confirm("确定注销并退出系统吗？", "提示", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
    lockScroll: false,
  }).then(() => {
    userStore
      .logout()
      .then(() => {
        tagsViewStore.delAllViews();
      })
      .then(() => {
        router.push(`/login?redirect=${route.fullPath}`);
      });
  });
}

onMounted(() => {
  void refresh();
  handleRealtimeSystem();
  realtimeManager.on("system", handleRealtimeSystem);
  realtimeManager.on("ReceiveNotice", handleRealtimeNotice);
});

onBeforeUnmount(() => {
  realtimeManager.off("system", handleRealtimeSystem);
  realtimeManager.off("ReceiveNotice", handleRealtimeNotice);
});
</script>

<style lang="scss" scoped>
.navbar__right {
  display: flex;
  align-items: center;
  justify-content: center;

  & > * {
    display: inline-block;
    min-width: 40px;
    height: $navbar-height;
    line-height: $navbar-height;
    color: var(--el-text-color);
    text-align: center;
    cursor: pointer;

    &:hover {
      background: rgb(0 0 0 / 10%);
    }
  }
  .user-profile {
    display: flex;
    align-items: center;
    justify-content: center;
    height: 100%;
    padding: 0 13px;

    &__avatar {
      width: 32px;
      height: 32px;
      border-radius: 50%;
    }

    &__name {
      margin-left: 10px;
    }
  }
}

.navbar-runtime {
  display: inline-flex;
  gap: 6px;
  align-items: center;
  justify-content: center;
  min-width: auto;
  padding: 0 12px;
  font-size: 12px;
  border-radius: 999px;

  &__dot {
    width: 8px;
    height: 8px;
    border-radius: 50%;

    &--connected {
      background: var(--el-color-success);
    }

    &--connecting {
      background: var(--el-color-warning);
    }

    &--disconnected {
      background: var(--el-color-info);
    }
  }

  &__text,
  &__divider {
    line-height: 1;
  }
}

.layout-top .navbar__right--white > *,
.layout-mix .navbar__right--white > * {
  color: #fff;
}

.navbar__right--dark > * {
  color: var(--el-text-color);
}

.dark .navbar__right > *:hover {
  color: #ccc;
}
</style>
