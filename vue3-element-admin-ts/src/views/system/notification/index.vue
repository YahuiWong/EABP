<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form :inline="true">
        <el-form-item label="关键字">
          <el-input v-model="query.keyword" placeholder="标题/内容" clearable />
        </el-form-item>
        <el-form-item label="发布状态">
          <el-select v-model="query.isPublished" clearable style="width: 140px">
            <el-option :value="true" label="已发布" />
            <el-option :value="false" label="未发布" />
          </el-select>
        </el-form-item>
        <el-form-item label="投递范围">
          <el-select v-model="query.targetScope" clearable style="width: 160px">
            <el-option v-for="item in targetScopes" :key="item.value" :label="item.label" :value="item.value" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="loadData">查询</el-button>
          <el-button @click="resetQuery">重置</el-button>
          <el-button type="success" icon="plus" @click="openDialog()">新增</el-button>
          <el-button type="warning" :disabled="selectedIds.length === 0" @click="batchPublish(true)">批量发布</el-button>
          <el-button :disabled="selectedIds.length === 0" @click="batchPublish(false)">批量下线</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <el-table v-loading="loading" :data="rows" border @selection-change="handleSelectionChange">
        <el-table-column type="selection" width="48" />
        <el-table-column prop="title" label="标题" min-width="180" />
        <el-table-column prop="type" label="类型" width="120" />
        <el-table-column label="范围" width="120">
          <template #default="scope">
            <el-tag>{{ scope.row.targetScope }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="目标" min-width="220" show-overflow-tooltip>
          <template #default="scope">
            {{ renderTargets(scope.row) }}
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="scope">
            <el-tag :type="scope.row.isPublished ? 'success' : 'info'">
              {{ scope.row.isPublished ? "已发布" : "未发布" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="publishedTime" label="发布时间" min-width="170" />
        <el-table-column prop="content" label="内容" min-width="260" show-overflow-tooltip />
        <el-table-column label="操作" width="260" fixed="right">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="openDialog(scope.row)">编辑</el-button>
            <el-button type="warning" link size="small" @click="togglePublish(scope.row)">
              {{ scope.row.isPublished ? "下线" : "发布" }}
            </el-button>
            <el-button type="danger" link size="small" @click="remove(scope.row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog v-model="dialog.visible" :title="dialog.title" width="720px" @close="resetForm">
      <el-form ref="formRef" :model="formData" :rules="rules" label-width="120px">
        <el-form-item label="标题" prop="title">
          <el-input v-model="formData.title" />
        </el-form-item>
        <el-form-item label="类型" prop="type">
          <el-input v-model="formData.type" />
        </el-form-item>
        <el-form-item label="投递范围" prop="targetScope">
          <el-select v-model="formData.targetScope" style="width: 240px">
            <el-option v-for="item in targetScopes" :key="item.value" :label="item.label" :value="item.value" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="formData.targetScope === 'Users'" label="目标用户ID" prop="targetUserIdsText">
          <el-input v-model="targetUserIdsText" type="textarea" :rows="3" placeholder="逗号分隔的用户 Id" />
        </el-form-item>
        <el-form-item v-if="formData.targetScope === 'Roles'" label="目标角色编码" prop="targetRoleNamesText">
          <el-input v-model="targetRoleNamesText" type="textarea" :rows="3" placeholder="逗号分隔的角色编码，如：admin,manager" />
        </el-form-item>
        <el-form-item label="内容" prop="content">
          <el-input v-model="formData.content" type="textarea" :rows="5" />
        </el-form-item>
        <el-form-item label="发布">
          <el-switch v-model="formData.isPublished" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submit">保存</el-button>
        <el-button @click="resetForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import NotificationAPI, {
  type NotificationForm,
  type NotificationQuery,
  type NotificationTargetScope,
  type NotificationVO,
} from "@/api/system/notification.api";

defineOptions({
  name: "NotificationManagement",
  inheritAttrs: false,
});

const targetScopes: Array<{ label: string; value: NotificationTargetScope }> = [
  { label: "全员", value: "All" },
  { label: "当前租户", value: "Tenant" },
  { label: "指定用户", value: "Users" },
  { label: "指定角色", value: "Roles" },
];

const loading = ref(false);
const rows = ref<NotificationVO[]>([]);
const selectedIds = ref<string[]>([]);
const formRef = ref();
const targetUserIdsText = ref("");
const targetRoleNamesText = ref("");

const query = reactive<NotificationQuery>({
  keyword: "",
  isPublished: undefined,
  targetScope: undefined,
});

const dialog = reactive({
  visible: false,
  title: "新增通知",
});

const formData = reactive<NotificationForm>({
  title: "",
  content: "",
  type: "System",
  isPublished: false,
  targetScope: "All",
  targetUserIds: [],
  targetRoleNames: [],
});

const rules = reactive({
  title: [{ required: true, message: "请输入标题", trigger: "blur" }],
  content: [{ required: true, message: "请输入内容", trigger: "blur" }],
  type: [{ required: true, message: "请输入类型", trigger: "blur" }],
  targetScope: [{ required: true, message: "请选择投递范围", trigger: "change" }],
});

async function loadData() {
  loading.value = true;
  try {
    rows.value = await NotificationAPI.getList(query);
  } finally {
    loading.value = false;
  }
}

function resetQuery() {
  query.keyword = "";
  query.isPublished = undefined;
  query.targetScope = undefined;
  loadData();
}

function handleSelectionChange(selection: NotificationVO[]) {
  selectedIds.value = selection.map((item) => item.id);
}

function resetFormData() {
  formData.id = undefined;
  formData.title = "";
  formData.content = "";
  formData.type = "System";
  formData.isPublished = false;
  formData.targetScope = "All";
  formData.targetUserIds = [];
  formData.targetRoleNames = [];
  formData.tenantId = undefined;
  targetUserIdsText.value = "";
  targetRoleNamesText.value = "";
}

function openDialog(row?: NotificationVO) {
  resetFormData();
  if (!row) {
    dialog.title = "新增通知";
    dialog.visible = true;
    return;
  }

  dialog.title = "编辑通知";
  formData.id = row.id;
  formData.title = row.title;
  formData.content = row.content;
  formData.type = row.type;
  formData.isPublished = row.isPublished;
  formData.targetScope = row.targetScope;
  formData.targetUserIds = [...row.targetUserIds];
  formData.targetRoleNames = [...row.targetRoleNames];
  targetUserIdsText.value = row.targetUserIds.join(",");
  targetRoleNamesText.value = row.targetRoleNames.join(",");
  dialog.visible = true;
}

async function submit() {
  await formRef.value.validate();
  const payload: NotificationForm = {
    ...formData,
    targetUserIds: normalizeItems(targetUserIdsText.value),
    targetRoleNames: normalizeItems(targetRoleNamesText.value),
  };
  await NotificationAPI.upsert(payload);
  ElMessage.success("保存成功");
  resetForm();
  await loadData();
}

async function togglePublish(row: NotificationVO) {
  await NotificationAPI.publish(row.id, !row.isPublished);
  ElMessage.success("状态已更新");
  await loadData();
}

async function batchPublish(isPublished: boolean) {
  await NotificationAPI.batchPublish({ ids: selectedIds.value, isPublished });
  ElMessage.success(isPublished ? "批量发布成功" : "批量下线成功");
  selectedIds.value = [];
  await loadData();
}

async function remove(row: NotificationVO) {
  await ElMessageBox.confirm(`确认删除通知 ${row.title} ?`, "提示", { type: "warning" });
  await NotificationAPI.deleteById(row.id);
  ElMessage.success("删除成功");
  await loadData();
}

function resetForm() {
  dialog.visible = false;
  resetFormData();
  formRef.value?.resetFields();
  formRef.value?.clearValidate();
}

function normalizeItems(text: string) {
  return text
    .split(",")
    .map((item) => item.trim())
    .filter(Boolean);
}

function renderTargets(row: NotificationVO) {
  if (row.targetScope === "Users") {
    return row.targetUserIds.join(", ") || "未指定";
  }
  if (row.targetScope === "Roles") {
    return row.targetRoleNames.join(", ") || "未指定";
  }
  if (row.targetScope === "Tenant") {
    return row.tenantId || "当前租户";
  }
  return "全员";
}

onMounted(() => {
  loadData();
});
</script>
