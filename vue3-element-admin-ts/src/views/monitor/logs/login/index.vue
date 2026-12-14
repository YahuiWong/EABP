<template>
  <div class="app-container">
    <div class="search-bar">
      <el-input v-model="queryForm.loginUser" placeholder="用户名" clearable style="width: 220px" />
      <el-input v-model="queryForm.loginIp" placeholder="客户端 IP" clearable style="width: 180px" />
      <el-button type="primary" icon="search" @click="loadData">查询</el-button>
      <el-button icon="refresh" @click="resetQuery">重置</el-button>
    </div>

    <el-card shadow="never">
      <template #header>
        <div class="flex items-center justify-between gap-3">
          <span>登录日志</span>
          <el-tag type="info">共 {{ totalCount }} 条</el-tag>
        </div>
      </template>

      <el-table v-loading="loading" :data="rows" border>
        <el-table-column prop="loginUser" label="用户名" min-width="140" />
        <el-table-column prop="logMsg" label="登录信息" min-width="220" />
        <el-table-column prop="loginIp" label="客户端 IP" min-width="140" />
        <el-table-column prop="loginLocation" label="登录地点" min-width="160" />
        <el-table-column prop="browser" label="浏览器" min-width="140" />
        <el-table-column prop="os" label="操作系统" min-width="180" />
        <el-table-column prop="creationTime" label="创建时间" min-width="180" />
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import LoginLogAPI from "@/api/system/login-log.api";
import { createLoginLogQuery, type LoginLogItem, type LoginLogQuery } from "./login-log";

defineOptions({
  name: "LoginLog",
  inheritAttrs: false,
});

const loading = ref(false);
const totalCount = ref(0);
const rows = ref<LoginLogItem[]>([]);

const queryForm = reactive<LoginLogQuery>(createLoginLogQuery());

async function loadData() {
  loading.value = true;
  try {
    const data = await LoginLogAPI.getPage(queryForm);
    rows.value = data.items;
    totalCount.value = data.totalCount;
  } finally {
    loading.value = false;
  }
}

function resetQuery() {
  queryForm.loginUser = "";
  queryForm.loginIp = "";
  queryForm.skipCount = 0;
  loadData();
}

onMounted(() => {
  loadData();
});
</script>
