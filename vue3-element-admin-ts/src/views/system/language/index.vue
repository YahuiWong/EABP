<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form :inline="true">
        <el-form-item label="Resource">
          <el-input v-model="query.resource" placeholder="Default" clearable />
        </el-form-item>
        <el-form-item label="Culture">
          <el-input v-model="query.culture" placeholder="en" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="loadData">查询</el-button>
          <el-button type="success" icon="plus" @click="openDialog()">新增词条</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <el-table v-loading="loading" :data="rows" border>
        <el-table-column prop="key" label="Key" min-width="260" />
        <el-table-column prop="value" label="Value" min-width="240" />
        <el-table-column prop="resource" label="Resource" width="120" />
        <el-table-column prop="culture" label="Culture" width="120" />
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="openDialog(scope.row)">编辑</el-button>
            <el-button type="danger" link size="small" @click="removeRow(scope.row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog v-model="dialog.visible" :title="dialog.title" width="560px" @close="resetForm">
      <el-form ref="formRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="Resource" prop="resource">
          <el-input v-model="formData.resource" />
        </el-form-item>
        <el-form-item label="Culture" prop="culture">
          <el-input v-model="formData.culture" />
        </el-form-item>
        <el-form-item label="Key" prop="key">
          <el-input v-model="formData.key" />
        </el-form-item>
        <el-form-item label="Value" prop="value">
          <el-input v-model="formData.value" type="textarea" :rows="3" />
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
import LanguageAPI, {
  type LanguageTextVO,
  type UpsertLanguageTextForm,
} from "@/api/system/language.api";

defineOptions({
  name: "LanguageManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const rows = ref<LanguageTextVO[]>([]);
const formRef = ref();

const query = reactive({
  resource: "Default",
  culture: "en",
});

const dialog = reactive({
  visible: false,
  title: "新增词条",
});

const formData = reactive<UpsertLanguageTextForm>({
  resource: "Default",
  culture: "en",
  key: "",
  value: "",
});

const rules = reactive({
  resource: [{ required: true, message: "请输入 resource", trigger: "blur" }],
  culture: [{ required: true, message: "请输入 culture", trigger: "blur" }],
  key: [{ required: true, message: "请输入 key", trigger: "blur" }],
  value: [{ required: true, message: "请输入 value", trigger: "blur" }],
});

async function loadData() {
  loading.value = true;
  try {
    rows.value = await LanguageAPI.getList(query.resource || "Default", query.culture || "en");
  } finally {
    loading.value = false;
  }
}

function openDialog(row?: LanguageTextVO) {
  dialog.visible = true;
  if (row) {
    dialog.title = "编辑词条";
    formData.resource = row.resource;
    formData.culture = row.culture;
    formData.key = row.key;
    formData.value = row.value;
    return;
  }

  dialog.title = "新增词条";
  formData.resource = query.resource || "Default";
  formData.culture = query.culture || "en";
  formData.key = "";
  formData.value = "";
}

async function submit() {
  await formRef.value.validate();
  await LanguageAPI.upsert({ ...formData });
  ElMessage.success("保存成功");
  resetForm();
  await loadData();
}

async function removeRow(row: LanguageTextVO) {
  await LanguageAPI.delete(row.resource, row.culture, row.key);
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
