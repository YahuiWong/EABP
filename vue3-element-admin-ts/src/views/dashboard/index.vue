<template>
  <div class="dashboard-workbench">
    <section class="dashboard-workbench__hero">
      <div class="dashboard-workbench__hero-main">
        <span class="dashboard-workbench__eyebrow">E.ABP Workbench</span>
        <h1 class="dashboard-workbench__title">工作台</h1>
        <p class="dashboard-workbench__greeting">{{ greeting }}</p>
        <p class="dashboard-workbench__summary">
          当前已登录为
          <strong>{{ displayName }}</strong>
          ，优先从快捷入口、消息通知和实时状态开始处理今天的工作。
        </p>
        <div class="dashboard-workbench__actions">
          <el-button type="primary" @click="goTo('/profile')">个人中心</el-button>
          <el-button @click="goTo('/my-notice')">我的通知</el-button>
        </div>
      </div>

      <div class="dashboard-workbench__hero-side">
        <img class="dashboard-workbench__avatar" :src="avatarUrl" alt="avatar" />
        <div class="dashboard-workbench__identity">
          <div class="dashboard-workbench__identity-name">{{ displayName }}</div>
          <div class="dashboard-workbench__identity-meta">
            <span>{{ rolesSummary }}</span>
            <span>{{ permsSummary }}</span>
          </div>
        </div>
      </div>
    </section>

    <section class="dashboard-workbench__stats">
      <article
        v-for="card in statCards"
        :key="card.title"
        class="dashboard-workbench__stat-card"
        :data-testid="card.testId"
      >
        <span class="dashboard-workbench__stat-label">{{ card.title }}</span>
        <strong class="dashboard-workbench__stat-value">{{ card.value }}</strong>
        <span class="dashboard-workbench__stat-description">{{ card.description }}</span>
      </article>
    </section>

    <section class="dashboard-workbench__grid">
      <el-card shadow="never" class="dashboard-workbench__panel" data-testid="dashboard-shortcuts">
        <template #header>
          <div class="dashboard-workbench__panel-header">
            <span>快捷入口</span>
            <span>{{ shortcuts.length }} 项</span>
          </div>
        </template>
        <div class="dashboard-workbench__shortcut-grid">
          <button
            v-for="item in shortcuts"
            :key="item.path"
            class="dashboard-workbench__shortcut"
            type="button"
            @click="goTo(item.path)"
          >
            <span class="dashboard-workbench__shortcut-title">{{ item.title }}</span>
            <span class="dashboard-workbench__shortcut-description">{{ item.description }}</span>
          </button>
        </div>
      </el-card>

      <el-card shadow="never" class="dashboard-workbench__panel" data-testid="dashboard-notifications">
        <template #header>
          <div class="dashboard-workbench__panel-header">
            <span>消息通知</span>
            <el-button link type="primary" @click="goTo('/my-notice')">查看全部</el-button>
          </div>
        </template>
        <div v-if="inboxLoading" class="dashboard-workbench__empty">正在加载通知...</div>
        <div v-else-if="previewNotifications.length === 0" class="dashboard-workbench__empty">
          当前没有待处理通知
        </div>
        <div v-else class="dashboard-workbench__notification-list">
          <button
            v-for="item in previewNotifications"
            :key="item.id"
            type="button"
            class="dashboard-workbench__notification"
            @click="goTo('/my-notice')"
          >
            <span class="dashboard-workbench__notification-title">{{ item.title }}</span>
            <span class="dashboard-workbench__notification-meta">
              {{ resolveNotificationDisplayTime(item) }}
            </span>
          </button>
        </div>
      </el-card>

      <el-card shadow="never" class="dashboard-workbench__panel" data-testid="dashboard-runtime">
        <template #header>
          <div class="dashboard-workbench__panel-header">
            <span>运行时状态</span>
            <span>{{ layoutLabel }}</span>
          </div>
        </template>
        <div class="dashboard-workbench__runtime-list">
          <div class="dashboard-workbench__runtime-item">
            <span>实时连接</span>
            <el-tag :type="realtimeTagType">{{ realtimeLabel }}</el-tag>
          </div>
          <div class="dashboard-workbench__runtime-item">
            <span>主题模式</span>
            <span>{{ themeLabel }}</span>
          </div>
          <div class="dashboard-workbench__runtime-item">
            <span>菜单布局</span>
            <span>{{ layoutLabel }}</span>
          </div>
          <div class="dashboard-workbench__runtime-item">
            <span>路由快照</span>
            <span>{{ routeSnapshotSummary }}</span>
          </div>
          <div class="dashboard-workbench__runtime-item">
            <span>通知入口</span>
            <span>{{ notificationEntryLabel }}</span>
          </div>
          <div class="dashboard-workbench__runtime-item">
            <span>推送通道</span>
            <span>{{ realtimeChannelLabel }}</span>
          </div>
        </div>
      </el-card>
    </section>
  </div>
</template>

<script setup lang="ts">
import { ThemeMode } from "@/enums/settings/theme.enum";
import { resolveNotificationDisplayTime, useNotificationInbox } from "@/composables";
import { usePermissionStore, useSettingsStore, useUserStore } from "@/store";
import realtimeManager from "@/utils/realtime-manager";

import {
  buildDashboardShortcuts,
  resolveDashboardGreeting,
  resolveLayoutModeLabel,
  resolveNotificationEntryLabel,
  resolveRealtimeChannelLabel,
  resolveRealtimeStatusLabel,
} from "./workbench";

defineOptions({
  name: "Dashboard",
});

const router = useRouter();
const userStore = useUserStore();
const permissionStore = usePermissionStore();
const settingsStore = useSettingsStore();
const {
  loading: inboxLoading,
  unreadCount,
  previewNotifications,
  refresh,
} = useNotificationInbox();

const realtimeReadyState = ref(realtimeManager.getReadyState());

const displayName = computed(() => {
  return (
    userStore.userInfo.nickname ||
    userStore.userInfo.username ||
    userStore.userInfo.name ||
    "当前用户"
  );
});

const avatarUrl = computed(() => {
  return userStore.userInfo.avatar || "https://dummyimage.com/120x120/f3f4f6/9ca3af&text=EABP";
});

const greeting = computed(() => resolveDashboardGreeting(new Date().getHours()));
const rolesSummary = computed(() => `角色 ${userStore.userInfo.roles?.length ?? 0}`);
const permsSummary = computed(() => `权限 ${userStore.userInfo.perms?.length ?? 0}`);
const shortcuts = computed(() => buildDashboardShortcuts(permissionStore.routes));
const realtimeLabel = computed(() => resolveRealtimeStatusLabel(realtimeReadyState.value));
const realtimeTagType = computed(() => {
  if (realtimeReadyState.value === WebSocket.OPEN) {
    return "success";
  }
  if (realtimeReadyState.value === WebSocket.CONNECTING) {
    return "warning";
  }
  return "info";
});
const layoutLabel = computed(() => resolveLayoutModeLabel(settingsStore.layout));
const notificationEntryLabel = computed(() => resolveNotificationEntryLabel());
const realtimeChannelLabel = computed(() => resolveRealtimeChannelLabel());
const themeLabel = computed(() => {
  return settingsStore.theme === ThemeMode.DARK ? "暗色主题" : "亮色主题";
});
const routeSnapshotSummary = computed(() => `动态路由 ${permissionStore.dynamicRoutes.length} 组`);

const statCards = computed(() => [
  {
    title: "未读通知",
    value: unreadCount.value,
    description: "从通知中心继续处理待办消息",
    testId: "dashboard-stat-unread",
  },
  {
    title: "快捷入口",
    value: shortcuts.value.length,
    description: "保留当前最常用的工作入口",
    testId: "dashboard-stat-shortcuts",
  },
  {
    title: "角色数量",
    value: userStore.userInfo.roles?.length ?? 0,
    description: "当前账号拥有的角色数",
    testId: "dashboard-stat-roles",
  },
  {
    title: "实时连接",
    value: realtimeLabel.value,
    description: "工作台与通知推送使用同一条实时通道",
    testId: "dashboard-stat-realtime",
  },
]);

const syncRealtimeState = () => {
  realtimeReadyState.value = realtimeManager.getReadyState();
};

function goTo(path: string) {
  router.push(path);
}

onMounted(() => {
  void refresh();
  syncRealtimeState();
  realtimeManager.on("system", syncRealtimeState);
});

onBeforeUnmount(() => {
  realtimeManager.off("system", syncRealtimeState);
});
</script>

<style lang="scss" scoped>
.dashboard-workbench {
  display: flex;
  flex-direction: column;
  gap: 20px;
  min-height: 100%;
  padding: 24px;
  background:
    radial-gradient(circle at top left, rgb(14 165 233 / 12%), transparent 32%),
    linear-gradient(180deg, rgb(248 250 252 / 95%), rgb(255 255 255 / 100%));

  &__hero {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(280px, 1fr);
    gap: 20px;
    padding: 28px;
    color: #0f172a;
    background:
      linear-gradient(135deg, rgb(15 23 42 / 0.96), rgb(30 41 59 / 0.88)),
      linear-gradient(45deg, rgb(14 165 233 / 0.2), transparent);
    border-radius: 24px;
    box-shadow: 0 20px 50px rgb(15 23 42 / 0.16);
  }

  &__hero-main {
    display: flex;
    flex-direction: column;
    gap: 12px;
    color: #e2e8f0;
  }

  &__eyebrow {
    font-size: 12px;
    font-weight: 700;
    letter-spacing: 0.18em;
    color: rgb(125 211 252 / 0.92);
    text-transform: uppercase;
  }

  &__title {
    margin: 0;
    font-size: clamp(30px, 4vw, 42px);
    font-weight: 800;
    line-height: 1.1;
    color: #f8fafc;
  }

  &__greeting {
    margin: 0;
    font-size: 18px;
    font-weight: 600;
  }

  &__summary {
    max-width: 680px;
    margin: 0;
    font-size: 14px;
    line-height: 1.7;
    color: rgb(226 232 240 / 0.88);
  }

  &__actions {
    display: flex;
    gap: 12px;
    margin-top: 8px;
  }

  &__hero-side {
    display: flex;
    gap: 16px;
    align-items: center;
    align-self: stretch;
    padding: 20px;
    background: rgb(255 255 255 / 0.08);
    border: 1px solid rgb(148 163 184 / 0.22);
    border-radius: 18px;
    backdrop-filter: blur(10px);
  }

  &__avatar {
    width: 84px;
    height: 84px;
    object-fit: cover;
    border: 3px solid rgb(255 255 255 / 0.18);
    border-radius: 50%;
  }

  &__identity {
    display: flex;
    flex-direction: column;
    gap: 8px;
    min-width: 0;
    color: #f8fafc;
  }

  &__identity-name {
    font-size: 22px;
    font-weight: 700;
  }

  &__identity-meta {
    display: flex;
    gap: 10px;
    flex-wrap: wrap;
    font-size: 13px;
    color: rgb(191 219 254 / 0.92);
  }

  &__stats {
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: 16px;
  }

  &__stat-card {
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 18px 20px;
    background: #fff;
    border: 1px solid rgb(226 232 240 / 0.95);
    border-radius: 18px;
    box-shadow: 0 12px 30px rgb(15 23 42 / 0.06);
  }

  &__stat-label {
    font-size: 12px;
    font-weight: 600;
    color: #64748b;
    letter-spacing: 0.04em;
  }

  &__stat-value {
    font-size: 28px;
    line-height: 1.1;
    color: #0f172a;
  }

  &__stat-description {
    font-size: 13px;
    line-height: 1.5;
    color: #64748b;
  }

  &__grid {
    display: grid;
    grid-template-columns: minmax(0, 1.35fr) minmax(0, 1fr) minmax(0, 0.9fr);
    gap: 16px;
  }

  &__panel {
    border: 1px solid rgb(226 232 240 / 0.95);
    border-radius: 20px;
  }

  &__panel-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    font-weight: 700;
    color: #0f172a;
  }

  &__shortcut-grid {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 12px;
  }

  &__shortcut {
    display: flex;
    flex-direction: column;
    gap: 6px;
    padding: 16px;
    text-align: left;
    cursor: pointer;
    background: linear-gradient(180deg, #fff, #f8fafc);
    border: 1px solid rgb(226 232 240 / 0.95);
    border-radius: 16px;
    transition:
      transform 160ms ease,
      box-shadow 160ms ease,
      border-color 160ms ease;

    &:hover {
      transform: translateY(-2px);
      border-color: rgb(14 165 233 / 0.45);
      box-shadow: 0 12px 24px rgb(14 165 233 / 0.1);
    }
  }

  &__shortcut-title {
    font-size: 15px;
    font-weight: 700;
    color: #0f172a;
  }

  &__shortcut-description {
    font-size: 13px;
    line-height: 1.5;
    color: #64748b;
  }

  &__notification-list {
    display: flex;
    flex-direction: column;
    gap: 10px;
  }

  &__notification {
    display: flex;
    flex-direction: column;
    gap: 4px;
    padding: 14px 16px;
    text-align: left;
    cursor: pointer;
    background: #f8fafc;
    border: 1px solid rgb(226 232 240 / 0.95);
    border-radius: 14px;
  }

  &__notification-title {
    overflow: hidden;
    font-size: 14px;
    font-weight: 600;
    color: #0f172a;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  &__notification-meta {
    font-size: 12px;
    color: #64748b;
  }

  &__runtime-list {
    display: flex;
    flex-direction: column;
    gap: 14px;
  }

  &__runtime-item {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 16px;
    font-size: 14px;
    color: #0f172a;
  }

  &__empty {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 240px;
    font-size: 14px;
    color: #64748b;
  }
}

.dark {
  .dashboard-workbench {
    background:
      radial-gradient(circle at top left, rgb(14 165 233 / 0.15%), transparent 28%),
      linear-gradient(180deg, rgb(2 6 23 / 0.98), rgb(15 23 42 / 1));

    &__stat-card,
    &__shortcut,
    &__notification,
    &__panel {
      background: rgb(15 23 42 / 0.92);
      border-color: rgb(51 65 85 / 0.95);
      box-shadow: none;
    }

    &__stat-value,
    &__panel-header,
    &__shortcut-title,
    &__runtime-item,
    &__notification-title {
      color: #e2e8f0;
    }

    &__stat-label,
    &__stat-description,
    &__shortcut-description,
    &__notification-meta,
    &__empty {
      color: #94a3b8;
    }
  }
}

@media (max-width: 1200px) {
  .dashboard-workbench {
    &__stats,
    &__grid {
      grid-template-columns: repeat(2, minmax(0, 1fr));
    }
  }
}

@media (max-width: 900px) {
  .dashboard-workbench {
    padding: 16px;

    &__hero,
    &__grid,
    &__stats {
      grid-template-columns: minmax(0, 1fr);
    }

    &__shortcut-grid {
      grid-template-columns: minmax(0, 1fr);
    }

    &__hero-side {
      align-items: flex-start;
    }
  }
}
</style>
