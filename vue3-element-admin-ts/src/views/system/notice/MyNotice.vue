<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form :inline="true">
        <el-form-item label="通知标题">
          <el-input
            v-model="query.keyword"
            placeholder="关键字"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>
        <el-form-item label="阅读状态">
          <el-select v-model="query.isRead" clearable style="width: 140px">
            <el-option :value="true" label="已读" />
            <el-option :value="false" label="未读" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleQuery">
            <template #icon><Search /></template>
            搜索
          </el-button>
          <el-button @click="handleResetQuery">
            <template #icon><Refresh /></template>
            重置
          </el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <el-table v-loading="loading" :data="pageData" highlight-current-row>
        <el-table-column type="index" label="序号" width="60" />
        <el-table-column label="通知标题" prop="title" min-width="220" />
        <el-table-column align="center" label="通知类型" prop="type" width="140" />
        <el-table-column align="center" label="发布时间" prop="publishedTime" width="180" />
        <el-table-column align="center" label="状态" width="100">
          <template #default="scope">
            <el-tag :type="scope.row.isRead ? 'success' : 'warning'">
              {{ scope.row.isRead ? "已读" : "未读" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column align="center" fixed="right" label="操作" width="180">
          <template #default="scope">
            <el-button type="primary" size="small" link @click="handleReadNotice(scope.row.id)"
              >查看</el-button
            >
            <el-button
              v-if="!scope.row.isRead"
              type="success"
              size="small"
              link
              @click="markRead(scope.row.id)"
            >
              标记已读
            </el-button>
            <el-button v-else type="warning" size="small" link @click="markUnread(scope.row.id)"
              >标记未读</el-button
            >
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog
      v-model="noticeDialogVisible"
      :title="noticeDetail?.title ?? '通知详情'"
      width="800px"
    >
      <div v-if="noticeDetail" class="notice-detail__wrapper">
        <div class="notice-detail__meta">
          <span>
            <el-icon><Timer /></el-icon>
            {{ resolveNotificationDisplayTime(noticeDetail) }}
          </span>
          <el-tag :type="noticeDetail.isRead ? 'success' : 'warning'" class="ml-3">
            {{ noticeDetail.isRead ? "已读" : "未读" }}
          </el-tag>
        </div>
        <div class="notice-detail__content">
          <div v-html="noticeDetail.content"></div>
        </div>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
defineOptions({
  name: "MyNotice",
  inheritAttrs: false,
});

import NotificationAPI, {
  type UserNotificationQuery,
  type UserNotificationVO,
} from "@/api/system/notification.api";
import { resolveNotificationDisplayTime, sortNotificationsByTime } from "@/composables";

const pageData = ref<UserNotificationVO[]>([]);
const loading = ref(false);
const noticeDialogVisible = ref(false);
const noticeDetail = ref<UserNotificationVO | null>(null);

const query = reactive<UserNotificationQuery>({
  keyword: "",
  isRead: undefined,
});

async function handleQuery() {
  loading.value = true;
  try {
    pageData.value = sortNotificationsByTime(await NotificationAPI.getMyList(query));
  } finally {
    loading.value = false;
  }
}

function handleResetQuery() {
  query.keyword = "";
  query.isRead = undefined;
  handleQuery();
}

async function handleReadNotice(id: string) {
  const detail = await NotificationAPI.getMyById(id);
  if (!detail) {
    ElMessage.warning("通知不存在或不可访问");
    await handleQuery();
    return;
  }

  if (!detail.isRead) {
    noticeDetail.value = await NotificationAPI.markRead(id);
  } else {
    noticeDetail.value = detail;
  }
  noticeDialogVisible.value = true;
  await handleQuery();
}

async function markRead(id: string) {
  await NotificationAPI.markRead(id);
  ElMessage.success("已标记为已读");
  await handleQuery();
}

async function markUnread(id: string) {
  await NotificationAPI.markUnread(id);
  ElMessage.success("已标记为未读");
  await handleQuery();
}

onMounted(() => {
  handleQuery();
});
</script>

<style lang="scss" scoped>
.notice-detail {
  &__wrapper {
    padding: 0 20px;
  }

  &__meta {
    display: flex;
    align-items: center;
    gap: 12px;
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
