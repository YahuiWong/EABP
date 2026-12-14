<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form :inline="true">
        <el-form-item label="TenantId">
          <el-input v-model="tenantId" placeholder="可选：租户ID，空表示Host" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="loadValueData">加载特性值</el-button>
          <el-button icon="refresh" @click="loadAll">刷新全部</el-button>
          <el-button type="success" icon="plus" @click="openDefinitionDialog()">新增功能定义</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never" class="mb-4">
      <template #header><span>功能值管理</span></template>
      <el-table v-loading="valueLoading" :data="featureRows" border>
        <el-table-column prop="key" label="Feature Key" min-width="220" />
        <el-table-column prop="name" label="名称" min-width="180" />
        <el-table-column prop="defaultValue" label="默认值" min-width="120" />
        <el-table-column label="当前值" min-width="180">
          <template #default="scope">
            <el-input v-model="scope.row.value" size="small" />
          </template>
        </el-table-column>
        <el-table-column label="已覆盖" width="120">
          <template #default="scope">
            <el-tag :type="scope.row.isOverridden ? 'success' : 'info'">
              {{ scope.row.isOverridden ? "是" : "否" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="120">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="saveValue(scope.row)">保存</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-card shadow="never">
      <template #header><span>功能定义管理</span></template>
      <el-table v-loading="definitionLoading" :data="definitions" border>
        <el-table-column prop="key" label="Key" min-width="220" />
        <el-table-column prop="name" label="名称" min-width="180" />
        <el-table-column prop="description" label="描述" min-width="220" />
        <el-table-column prop="defaultValue" label="默认值" min-width="120" />
        <el-table-column label="操作" fixed="right" width="160">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="openDefinitionDialog(scope.row)">编辑</el-button>
            <el-button type="danger" link size="small" @click="removeDefinition(scope.row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog v-model="definitionDialog.visible" :title="definitionDialog.title" width="620px" @close="resetDefinitionForm">
      <el-form ref="definitionFormRef" :model="definitionForm" :rules="definitionRules" label-width="100px">
        <el-form-item label="Key" prop="key">
          <el-input v-model="definitionForm.key" />
        </el-form-item>
        <el-form-item label="名称" prop="name">
          <el-input v-model="definitionForm.name" />
        </el-form-item>
        <el-form-item label="默认值" prop="defaultValue">
          <el-input v-model="definitionForm.defaultValue" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="definitionForm.description" type="textarea" :rows="3" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitDefinition">保存</el-button>
        <el-button @click="resetDefinitionForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import FeatureAPI, {
  type FeatureDefinitionForm,
  type FeatureDefinitionVO,
  type FeatureValueVO,
  type SetFeatureValueForm,
} from "@/api/system/feature.api";

defineOptions({
  name: "FeatureManagement",
  inheritAttrs: false,
});

interface FeatureRow extends FeatureDefinitionVO {
  value: string;
  isOverridden: boolean;
}

const valueLoading = ref(false);
const definitionLoading = ref(false);
const tenantId = ref("");
const definitions = ref<FeatureDefinitionVO[]>([]);
const featureRows = ref<FeatureRow[]>([]);
const definitionFormRef = ref();
const editingDefinitionId = ref<string>();

const definitionDialog = reactive({
  visible: false,
  title: "新增功能定义",
});

const definitionForm = reactive<FeatureDefinitionForm>({
  key: "",
  name: "",
  defaultValue: "",
  description: "",
});

const definitionRules = reactive({
  key: [{ required: true, message: "请输入Key", trigger: "blur" }],
  name: [{ required: true, message: "请输入名称", trigger: "blur" }],
  defaultValue: [{ required: true, message: "请输入默认值", trigger: "blur" }],
});

async function loadDefinitions() {
  definitionLoading.value = true;
  try {
    definitions.value = await FeatureAPI.getDefinitions();
  } finally {
    definitionLoading.value = false;
  }
}

async function loadValueData() {
  valueLoading.value = true;
  try {
    const values = await FeatureAPI.getValues(tenantId.value || undefined);
    const valueMap = new Map(values.map((x: FeatureValueVO) => [x.key, x]));

    featureRows.value = definitions.value.map((definition) => {
      const value = valueMap.get(definition.key);
      return {
        ...definition,
        value: value?.value ?? definition.defaultValue,
        isOverridden: value?.isOverridden ?? false,
      };
    });
  } finally {
    valueLoading.value = false;
  }
}

async function loadAll() {
  await loadDefinitions();
  await loadValueData();
}

async function saveValue(row: FeatureRow) {
  const payload: SetFeatureValueForm = {
    key: row.key,
    value: row.value,
    tenantId: tenantId.value || undefined,
  };

  await FeatureAPI.setValue(payload);
  ElMessage.success("保存成功");
  await loadValueData();
}

function openDefinitionDialog(row?: FeatureDefinitionVO) {
  definitionDialog.visible = true;
  if (!row) {
    definitionDialog.title = "新增功能定义";
    editingDefinitionId.value = undefined;
    definitionForm.key = "";
    definitionForm.name = "";
    definitionForm.defaultValue = "";
    definitionForm.description = "";
    return;
  }

  definitionDialog.title = "编辑功能定义";
  editingDefinitionId.value = row.id;
  definitionForm.key = row.key;
  definitionForm.name = row.name;
  definitionForm.defaultValue = row.defaultValue;
  definitionForm.description = row.description || "";
}

async function submitDefinition() {
  await definitionFormRef.value.validate();
  const payload: FeatureDefinitionForm = { ...definitionForm };

  if (editingDefinitionId.value) {
    await FeatureAPI.updateDefinition(editingDefinitionId.value, payload);
  } else {
    await FeatureAPI.createDefinition(payload);
  }

  ElMessage.success("保存成功");
  resetDefinitionForm();
  await loadAll();
}

async function removeDefinition(row: FeatureDefinitionVO) {
  await FeatureAPI.deleteDefinition(row.id);
  ElMessage.success("删除成功");
  await loadAll();
}

function resetDefinitionForm() {
  definitionDialog.visible = false;
  definitionFormRef.value?.clearValidate();
}

onMounted(async () => {
  await loadAll();
});
</script>
