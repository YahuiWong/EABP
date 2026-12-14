<template>
  <div class="app-container">
    <div class="search-bar">
      <el-button type="primary" icon="refresh" @click="loadData">刷新</el-button>
      <el-button type="success" icon="plus" @click="openDialog()">新增</el-button>
    </div>

    <el-card shadow="never">
      <el-table v-loading="loading" :data="rows" border>
        <el-table-column prop="key" label="Key" min-width="180" />
        <el-table-column prop="name" label="名称" min-width="160" />
        <el-table-column prop="description" label="描述" min-width="220" />
        <el-table-column label="启用" width="90">
          <template #default="scope">
            <el-tag :type="scope.row.isEnabled ? 'success' : 'info'">
              {{ scope.row.isEnabled ? "是" : "否" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="lastModificationTime" label="更新时间" min-width="180" />
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="openDialog(scope.row)">编辑</el-button>
            <el-button type="danger" link size="small" @click="remove(scope.row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog v-model="dialog.visible" :title="dialog.title" width="560px" @close="resetForm">
      <el-form ref="formRef" :model="formData" :rules="rules" label-width="90px">
        <el-form-item label="Key" prop="key">
          <el-input v-model="formData.key" :disabled="editing" />
        </el-form-item>
        <el-form-item label="名称" prop="name">
          <el-input v-model="formData.name" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="formData.description" type="textarea" :rows="3" />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="formData.isEnabled" />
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
import WorkflowAPI, {
  type WorkflowDefinitionForm,
  type WorkflowDefinitionVO,
} from "@/api/system/workflow.api";

defineOptions({
  name: "WorkflowManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const rows = ref<WorkflowDefinitionVO[]>([]);
const formRef = ref();
const editing = ref(false);

const dialog = reactive({
  visible: false,
  title: "新增工作流",
});

const formData = reactive<WorkflowDefinitionForm>({
  key: "",
  name: "",
  description: "",
  isEnabled: true,
});

const rules = reactive({
  key: [{ required: true, message: "请输入 Key", trigger: "blur" }],
  name: [{ required: true, message: "请输入名称", trigger: "blur" }],
});

async function loadData() {
  loading.value = true;
  try {
    rows.value = await WorkflowAPI.getList();
  } finally {
    loading.value = false;
  }
}

function openDialog(row?: WorkflowDefinitionVO) {
  dialog.visible = true;
  if (!row) {
    dialog.title = "新增工作流";
    editing.value = false;
    formData.key = "";
    formData.name = "";
    formData.description = "";
    formData.isEnabled = true;
    return;
  }

  dialog.title = "编辑工作流";
  editing.value = true;
  formData.key = row.key;
  formData.name = row.name;
  formData.description = row.description;
  formData.isEnabled = row.isEnabled;
}

async function submit() {
  await formRef.value.validate();
  await WorkflowAPI.upsert({ ...formData });
  ElMessage.success("保存成功");
  resetForm();
  await loadData();
}

async function remove(row: WorkflowDefinitionVO) {
  await WorkflowAPI.deleteByKey(row.key);
  ElMessage.success("删除成功");
  await loadData();
}

function resetForm() {
  dialog.visible = false;
  formRef.value?.clearValidate();
}

onMounted(() => {
  loadData();
});
</script>
