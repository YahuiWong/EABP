<template>
  <div class="app-container">
    <div class="search-bar">
      <el-input v-model="queryForm.userName" placeholder="用户名" clearable style="width: 220px" />
      <el-input
        v-model="queryForm.clientIp"
        placeholder="客户端 IP"
        clearable
        style="width: 180px"
      />
      <el-select
        v-model="queryForm.eventType"
        placeholder="事件类型"
        clearable
        style="width: 160px"
      >
        <el-option
          v-for="item in eventTypeOptions"
          :key="item.value"
          :label="item.label"
          :value="item.value"
        />
      </el-select>
      <el-button type="primary" icon="search" @click="loadData">查询</el-button>
      <el-button icon="refresh" @click="resetQuery">重置</el-button>
    </div>

    <el-card shadow="never">
      <template #header>
        <div class="flex items-center justify-between gap-3">
          <span>审计日志</span>
          <el-tag type="info">共 {{ totalCount }} 条</el-tag>
        </div>
      </template>

      <el-table v-loading="loading" :data="rows" border>
        <el-table-column label="事件类型" width="110">
          <template #default="scope">
            <el-tag>{{ getEventTypeLabel(scope.row.eventType) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="级别" width="90">
          <template #default="scope">
            <el-tag :type="getSeverityTag(scope.row.severity)">
              {{ getSeverityLabel(scope.row.severity) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="action" label="动作" min-width="220" />
        <el-table-column prop="userName" label="用户名" min-width="140" />
        <el-table-column prop="clientIp" label="客户端 IP" min-width="140" />
        <el-table-column label="成功" width="90">
          <template #default="scope">
            <el-tag :type="scope.row.isSuccess ? 'success' : 'danger'">
              {{ scope.row.isSuccess ? "是" : "否" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="requestPath" label="请求路径" min-width="180" />
        <el-table-column prop="creationTime" label="创建时间" min-width="180" />
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import AuditLogAPI, { type AuditLogItem, type AuditLogQuery } from "@/api/system/audit-log.api";

defineOptions({
  name: "AuditLogManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const totalCount = ref(0);
const rows = ref<AuditLogItem[]>([]);

const queryForm = reactive<AuditLogQuery>({
  eventType: undefined,
  userName: "",
  clientIp: "",
  skipCount: 0,
  maxResultCount: 20,
});

const eventTypeOptions = [
  { label: "操作", value: 0 },
  { label: "登录", value: 1 },
  { label: "业务", value: 2 },
];

async function loadData() {
  loading.value = true;
  try {
    const data = await AuditLogAPI.getList({ ...queryForm });
    rows.value = data.items;
    totalCount.value = data.totalCount;
  } finally {
    loading.value = false;
  }
}

function resetQuery() {
  queryForm.eventType = undefined;
  queryForm.userName = "";
  queryForm.clientIp = "";
  queryForm.skipCount = 0;
  loadData();
}

function getEventTypeLabel(eventType: number) {
  return eventTypeOptions.find((item) => item.value === eventType)?.label ?? `未知(${eventType})`;
}

function getSeverityLabel(severity: number) {
  switch (severity) {
    case 0:
      return "Info";
    case 1:
      return "Warning";
    case 2:
      return "Error";
    default:
      return `未知(${severity})`;
  }
}

function getSeverityTag(severity: number) {
  switch (severity) {
    case 1:
      return "warning";
    case 2:
      return "danger";
    default:
      return "info";
  }
}

onMounted(() => {
  loadData();
});
</script>
