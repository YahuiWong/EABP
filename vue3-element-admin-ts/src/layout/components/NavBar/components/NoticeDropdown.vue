<template>
  <el-dropdown
    class="notice-dropdown"
    trigger="click"
    @visible-change="handleDropdownVisibleChange"
  >
    <div class="notice-dropdown__trigger" data-testid="notice-dropdown-trigger">
      <el-badge
        :hidden="unreadCount === 0"
        :max="99"
        :value="unreadCount"
        class="notice-dropdown__badge"
      >
        <div class="i-ep:bell-filled notice-dropdown__icon" />
      </el-badge>
    </div>

    <template #dropdown>
      <el-dropdown-menu class="notice-dropdown__menu">
        <el-dropdown-item disabled class="notice-dropdown__summary">
          <div class="notice-dropdown__summary-row">
            <span>消息通知</span>
            <el-tag size="small" :type="unreadCount > 0 ? 'danger' : 'info'">
              {{ unreadCount }} 未读
            </el-tag>
          </div>
        </el-dropdown-item>

        <el-dropdown-item v-if="loading" disabled class="notice-dropdown__empty">
          正在加载通知...
        </el-dropdown-item>

        <template v-else-if="previewNotifications.length > 0">
          <el-dropdown-item
            v-for="item in previewNotifications"
            :key="item.id"
            class="notice-dropdown__item"
            @click="handleNoticeClick(item.id)"
          >
            <div class="notice-dropdown__item-header">
              <span class="notice-dropdown__item-title">{{ item.title }}</span>
              <span v-if="!item.isRead" class="notice-dropdown__item-dot" />
            </div>
            <div class="notice-dropdown__item-meta">
              {{ resolveNotificationDisplayTime(item) }}
            </div>
            <div class="notice-dropdown__item-content">{{ item.content }}</div>
          </el-dropdown-item>
        </template>

        <el-dropdown-item v-else disabled class="notice-dropdown__empty">
          暂无通知
        </el-dropdown-item>

        <el-dropdown-item divided class="notice-dropdown__footer" @click="openMyNoticeCenter">
          查看全部
        </el-dropdown-item>
      </el-dropdown-menu>
    </template>
  </el-dropdown>

  <el-dialog
    v-model="detailDialogVisible"
    :title="activeNotification?.title ?? '通知详情'"
    width="800px"
    @close="closeNotificationDialog"
  >
    <div v-if="activeNotification" class="notice-detail__wrapper">
      <div class="notice-detail__meta">
        <span>
          <el-icon><Timer /></el-icon>
          {{ resolveNotificationDisplayTime(activeNotification) }}
        </span>
        <el-tag :type="activeNotification.isRead ? 'success' : 'warning'" class="ml-3">
          {{ activeNotification.isRead ? "已读" : "未读" }}
        </el-tag>
      </div>
      <div class="notice-detail__content">
        <div v-html="activeNotification.content"></div>
      </div>
    </div>
  </el-dialog>
</template>

<script setup lang="ts">
import { resolveNotificationDisplayTime, useNotificationInbox } from "@/composables";
import realtimeManager from "@/utils/realtime-manager";

const router = useRouter();
const {
  loading,
  unreadCount,
  previewNotifications,
  detailDialogVisible,
  activeNotification,
  refresh,
  openNotification,
  closeNotificationDialog,
} = useNotificationInbox();

const handleRealtimeNotice = () => {
  void refresh();
};

async function handleDropdownVisibleChange(visible: boolean) {
  if (!visible) {
    return;
  }
  await refresh();
}

async function handleNoticeClick(id: string) {
  const detail = await openNotification(id);
  if (!detail) {
    ElMessage.warning("通知不存在或不可访问");
  }
}

function openMyNoticeCenter() {
  router.push({ name: "MyNotice" });
}

onMounted(() => {
  void refresh();
  realtimeManager.on("ReceiveNotice", handleRealtimeNotice);
});

onBeforeUnmount(() => {
  realtimeManager.off("ReceiveNotice", handleRealtimeNotice);
});
</script>

<style lang="scss" scoped>
.notice-dropdown {
  display: flex;
  align-items: center;
  justify-content: center;

  &__trigger {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 100%;
    height: 100%;
  }

  &__badge {
    display: inline-flex;
    align-items: center;
    justify-content: center;
  }

  &__icon {
    font-size: 18px;
    line-height: 1;
  }

  &__menu {
    width: 340px;
    padding: 0;
  }

  &__summary,
  &__empty,
  &__footer {
    justify-content: center;
  }

  &__summary-row {
    display: flex;
    gap: 8px;
    align-items: center;
    justify-content: space-between;
    width: 100%;
    font-weight: 600;
  }

  &__item {
    display: block;
    white-space: normal;
  }

  &__item-header {
    display: flex;
    gap: 8px;
    align-items: center;
    justify-content: space-between;
  }

  &__item-title {
    display: inline-block;
    max-width: 250px;
    overflow: hidden;
    font-weight: 600;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  &__item-dot {
    flex: none;
    width: 8px;
    height: 8px;
    background: var(--el-color-danger);
    border-radius: 50%;
  }

  &__item-meta {
    margin-top: 4px;
    font-size: 12px;
    color: var(--el-text-color-secondary);
  }

  &__item-content {
    display: -webkit-box;
    margin-top: 4px;
    overflow: hidden;
    font-size: 12px;
    color: var(--el-text-color-secondary);
    text-overflow: ellipsis;
    white-space: normal;
    -webkit-line-clamp: 2;
    -webkit-box-orient: vertical;
  }
}

.notice-detail {
  &__wrapper {
    padding: 0 20px;
  }

  &__meta {
    display: flex;
    gap: 12px;
    align-items: center;
    margin-bottom: 16px;
    font-size: 13px;
    color: var(--el-text-color-secondary);
  }

  &__content {
    max-height: 60vh;
    padding-top: 16px;
    margin-bottom: 24px;
    overflow-y: auto;
    border-top: 1px solid var(--el-border-color);
  }
}
</style>
