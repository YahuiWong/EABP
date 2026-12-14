<template>
  <div class="app-container">
    <el-card shadow="never" class="mb-3">
      <el-form :inline="true" class="search-bar">
        <el-form-item label="作用域">
          <el-select v-model="query.scope" style="width: 140px" @change="handleScopeChange">
            <el-option :value="0" label="Global" />
            <el-option :value="1" label="Tenant" />
            <el-option :value="2" label="User" />
            <el-option :value="3" label="Role" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="query.scope !== 0" label="ScopeKey">
          <el-input v-model="query.scopeKey" placeholder="请输入 ScopeKey" style="width: 220px" clearable />
        </el-form-item>
        <el-form-item v-if="query.scope === 2" label="TenantScopeKey">
          <el-input v-model="query.tenantScopeKey" placeholder="可选，用于 User->Tenant 继承" style="width: 220px" clearable />
        </el-form-item>
        <el-form-item label="关键字">
          <el-input v-model="query.keyword" placeholder="设置名/设置键" style="width: 220px" clearable @keyup.enter="loadItems" />
        </el-form-item>
        <el-form-item label="显示敏感值">
          <el-switch v-model="query.includeSensitive" />
        </el-form-item>
        <el-form-item label="仅显示覆盖">
          <el-switch v-model="query.onlyOverridden" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="loadItems">查询</el-button>
          <el-button icon="refresh" @click="reloadAll">刷新</el-button>
          <el-button type="warning" @click="groupDialog.visible = true">分组管理</el-button>
          <el-button type="success" icon="plus" :disabled="!activeGroupId" @click="openDefinitionDialog()">新增配置项</el-button>
          <el-button type="primary" :disabled="dirtyRows.length === 0 || !activeGroupId" @click="saveAllChanges">
            批量保存({{ dirtyRows.length }})
          </el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <el-card shadow="never">
      <template v-if="tabs.length > 0">
        <el-tabs v-model="activeGroupId" type="border-card" @tab-change="handleTabChange">
          <el-tab-pane v-for="tab in tabs" :key="tab.id" :name="tab.id">
            <template #label>
              <span>{{ tab.groupName }}</span>
              <el-tag class="ml-2" size="small" type="info">{{ tab.definitionCount }}</el-tag>
            </template>
          </el-tab-pane>
        </el-tabs>

        <el-table v-loading="loading" :data="rows" border class="mt-4">
          <el-table-column prop="settingName" label="配置名称" min-width="160" />
          <el-table-column prop="settingKey" label="配置键" min-width="220" />
          <el-table-column prop="settingType" label="类型" width="120" />
          <el-table-column prop="defaultValue" label="默认值" min-width="140" show-overflow-tooltip />
          <el-table-column prop="effectiveValue" label="生效值" min-width="180" show-overflow-tooltip />
          <el-table-column label="当前作用域值" min-width="260">
            <template #default="scope">
              <el-input
                v-model="editableValues[scope.row.settingKey]"
                :placeholder="scope.row.isSensitive && scope.row.isValueMasked ? '敏感值已隐藏，可输入新值覆盖' : '请输入值'"
                clearable
              />
            </template>
          </el-table-column>
          <el-table-column label="来源" width="120">
            <template #default="scope">
              <el-tag :type="valueSourceTagType(scope.row.valueSource)">{{ valueSourceLabel(scope.row.valueSource) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="继承" width="80">
            <template #default="scope">
              <el-tag :type="scope.row.isInherited ? 'success' : 'warning'">
                {{ scope.row.isInherited ? "是" : "否" }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="敏感" width="80">
            <template #default="scope">
              <el-tag :type="scope.row.isSensitive ? 'danger' : 'info'">
                {{ scope.row.isSensitive ? "是" : "否" }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="300" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" :disabled="!isRowDirty(scope.row)" @click="saveRow(scope.row)">
                保存
              </el-button>
              <el-button type="warning" link size="small" :disabled="!scope.row.hasOverride" @click="resetRow(scope.row)">
                重置
              </el-button>
              <el-button type="primary" link size="small" @click="openDefinitionDialog(scope.row)">编辑项</el-button>
              <el-button type="danger" link size="small" @click="removeDefinition(scope.row)">删除项</el-button>
            </template>
          </el-table-column>
        </el-table>
      </template>

      <el-empty v-else description="暂无分组，请先创建 SettingGroup">
        <el-button type="primary" @click="groupDialog.visible = true">新建分组</el-button>
      </el-empty>
    </el-card>

    <el-dialog v-model="definitionDialog.visible" :title="definitionDialog.title" width="640px" @close="resetDefinitionForm">
      <el-form ref="definitionFormRef" :model="definitionForm" :rules="definitionRules" label-width="120px">
        <el-form-item label="配置名称" prop="settingName">
          <el-input v-model="definitionForm.settingName" />
        </el-form-item>
        <el-form-item label="显示名称">
          <el-input v-model="definitionForm.displayName" />
        </el-form-item>
        <el-form-item label="配置键" prop="settingKey">
          <el-input v-model="definitionForm.settingKey" :disabled="!!editingDefinitionId" />
        </el-form-item>
        <el-form-item label="配置类型">
          <el-input v-model="definitionForm.settingType" placeholder="string/bool/int/json..." />
        </el-form-item>
        <el-form-item label="默认值">
          <el-input v-model="definitionForm.defaultValue" />
        </el-form-item>
        <el-form-item label="Global值" prop="settingValue">
          <el-input v-model="definitionForm.settingValue" type="textarea" :rows="3" />
        </el-form-item>
        <el-form-item label="允许作用域">
          <el-input v-model="definitionForm.allowedScopes" placeholder="如：Tenant,User,Role" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="definitionForm.description" type="textarea" :rows="2" />
        </el-form-item>
        <el-form-item label="排序">
          <el-input-number v-model="definitionForm.orderNum" :min="0" />
        </el-form-item>
        <el-form-item label="继承">
          <el-switch v-model="definitionForm.isInherited" />
        </el-form-item>
        <el-form-item label="客户端可见">
          <el-switch v-model="definitionForm.isVisibleToClients" />
        </el-form-item>
        <el-form-item label="敏感值">
          <el-switch v-model="definitionForm.isSensitive" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitDefinition">保存</el-button>
        <el-button @click="resetDefinitionForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="groupDialog.visible" title="SettingGroup 管理" width="820px" @close="resetGroupForm">
      <el-form ref="groupFormRef" :model="groupForm" :rules="groupRules" :inline="true">
        <el-form-item label="分组名称" prop="groupName">
          <el-input v-model="groupForm.groupName" />
        </el-form-item>
        <el-form-item label="分组键" prop="groupKey">
          <el-input v-model="groupForm.groupKey" />
        </el-form-item>
        <el-form-item label="排序">
          <el-input-number v-model="groupForm.sort" :min="0" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="groupForm.description" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="submitGroup">{{ groupEditingId ? "更新" : "新增" }}</el-button>
          <el-button @click="resetGroupForm">清空</el-button>
        </el-form-item>
      </el-form>

      <el-table :data="groups" border class="mt-4">
        <el-table-column prop="groupName" label="分组名称" min-width="140" />
        <el-table-column prop="groupKey" label="分组键" min-width="180" />
        <el-table-column prop="sort" label="排序" width="80" />
        <el-table-column prop="description" label="描述" min-width="220" />
        <el-table-column label="操作" width="160" fixed="right">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="editGroup(scope.row)">编辑</el-button>
            <el-button type="danger" link size="small" @click="removeGroup(scope.row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import SettingAPI, {
  type SettingBatchResultVO,
  type SettingForm,
  type SettingGroupForm,
  type SettingGroupResolveQuery,
  type SettingGroupTabVO,
  type SettingGroupVO,
  type SettingResolvedItemVO,
} from "@/api/system/setting.api";

defineOptions({
  name: "SettingManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const rows = ref<SettingResolvedItemVO[]>([]);
const tabs = ref<SettingGroupTabVO[]>([]);
const groups = ref<SettingGroupVO[]>([]);
const activeGroupId = ref("");

const editableValues = reactive<Record<string, string>>({});

const query = reactive<SettingGroupResolveQuery>({
  scope: 0,
  scopeKey: "",
  tenantScopeKey: "",
  includeSensitive: false,
  onlyOverridden: false,
  keyword: "",
});

const definitionDialog = reactive({
  visible: false,
  title: "新增配置项",
});

const groupDialog = reactive({
  visible: false,
});

const definitionFormRef = ref();
const groupFormRef = ref();

const editingDefinitionId = ref<string>();
const groupEditingId = ref<string>();

const definitionForm = reactive<SettingForm>({
  settingName: "",
  settingKey: "",
  settingValue: "",
  settingType: "string",
  groupId: "",
  scope: 0,
  scopeKey: "",
  isSensitive: false,
  displayName: "",
  description: "",
  defaultValue: "",
  isInherited: true,
  isVisibleToClients: false,
  allowedScopes: "Tenant,User,Role",
  orderNum: 0,
});

const groupForm = reactive<SettingGroupForm>({
  groupName: "",
  groupKey: "",
  description: "",
  sort: 0,
});

const definitionRules = reactive({
  settingName: [{ required: true, message: "请输入配置名称", trigger: "blur" }],
  settingKey: [{ required: true, message: "请输入配置键", trigger: "blur" }],
  settingValue: [{ required: true, message: "请输入配置值", trigger: "blur" }],
});

const groupRules = reactive({
  groupName: [{ required: true, message: "请输入分组名称", trigger: "blur" }],
  groupKey: [{ required: true, message: "请输入分组键", trigger: "blur" }],
});

const dirtyRows = computed(() => rows.value.filter((row) => isRowDirty(row)));

function valueSourceLabel(source: number) {
  const map: Record<number, string> = {
    0: "None",
    1: "User",
    2: "Tenant",
    3: "Role",
    4: "Global",
    5: "Config",
    6: "Default",
  };
  return map[source] || "Unknown";
}

function valueSourceTagType(source: number): "success" | "warning" | "info" | "primary" | "danger" {
  if (source === 1 || source === 2 || source === 3) return "success";
  if (source === 4) return "primary";
  if (source === 5 || source === 6) return "warning";
  if (source === 0) return "danger";
  return "info";
}

function isRowDirty(row: SettingResolvedItemVO) {
  const current = row.currentValue ?? "";
  const editing = editableValues[row.settingKey] ?? "";
  return current !== editing;
}

function handleScopeChange() {
  if (query.scope === 0) {
    query.scopeKey = "";
    query.tenantScopeKey = "";
  }
}

async function loadGroupsAndTabs() {
  groups.value = await SettingAPI.getGroupList();
  tabs.value = await SettingAPI.getGroupTabs();

  if (!activeGroupId.value && tabs.value.length > 0) {
    activeGroupId.value = tabs.value[0].id;
  }
}

async function loadItems() {
  if (!activeGroupId.value) {
    rows.value = [];
    return;
  }

  if (query.scope !== 0 && !query.scopeKey) {
    ElMessage.warning("非 Global 作用域必须填写 ScopeKey");
    return;
  }

  loading.value = true;
  try {
    const data = await SettingAPI.getGroupItems(activeGroupId.value, {
      ...query,
      keyword: query.keyword || undefined,
      scopeKey: query.scope === 0 ? undefined : query.scopeKey || undefined,
      tenantScopeKey: query.scope === 2 ? query.tenantScopeKey || undefined : undefined,
    });

    rows.value = data.items;
    Object.keys(editableValues).forEach((key) => {
      delete editableValues[key];
    });

    rows.value.forEach((row) => {
      editableValues[row.settingKey] = row.currentValue ?? "";
    });
  } finally {
    loading.value = false;
  }
}

async function reloadAll() {
  await loadGroupsAndTabs();
  await loadItems();
}

async function handleTabChange() {
  await loadItems();
}

async function saveRow(row: SettingResolvedItemVO) {
  if (!activeGroupId.value) return;

  const payloadValue = editableValues[row.settingKey] ?? "";
  await SettingAPI.batchSetGroupItems(activeGroupId.value, {
    scope: query.scope,
    scopeKey: query.scope === 0 ? undefined : query.scopeKey || undefined,
    items: [
      {
        settingKey: row.settingKey,
        settingValue: payloadValue,
      },
    ],
  });

  ElMessage.success("保存成功");
  await loadItems();
}

async function saveAllChanges() {
  if (!activeGroupId.value) return;
  const changed = rows.value
    .filter((row) => isRowDirty(row))
    .map((row) => ({
      settingKey: row.settingKey,
      settingValue: editableValues[row.settingKey] ?? "",
    }));

  if (changed.length === 0) {
    return;
  }

  const result: SettingBatchResultVO = await SettingAPI.batchSetGroupItems(activeGroupId.value, {
    scope: query.scope,
    scopeKey: query.scope === 0 ? undefined : query.scopeKey || undefined,
    items: changed,
  });

  ElMessage.success(`批量保存成功，影响 ${result.affectedCount} 项`);
  await loadItems();
}

async function resetRow(row: SettingResolvedItemVO) {
  if (!activeGroupId.value) return;

  await SettingAPI.batchResetGroupItems(activeGroupId.value, {
    scope: query.scope,
    scopeKey: query.scope === 0 ? undefined : query.scopeKey || undefined,
    settingKeys: [row.settingKey],
  });

  ElMessage.success("已重置");
  await loadItems();
}

function openDefinitionDialog(row?: SettingResolvedItemVO) {
  if (!activeGroupId.value) {
    ElMessage.warning("请先选择分组");
    return;
  }

  definitionDialog.visible = true;
  definitionForm.groupId = activeGroupId.value;
  definitionForm.scope = 0;
  definitionForm.scopeKey = "";

  if (!row) {
    definitionDialog.title = "新增配置项";
    editingDefinitionId.value = undefined;
    definitionForm.settingName = "";
    definitionForm.displayName = "";
    definitionForm.settingKey = "";
    definitionForm.settingType = "string";
    definitionForm.settingValue = "";
    definitionForm.defaultValue = "";
    definitionForm.description = "";
    definitionForm.allowedScopes = "Tenant,User,Role";
    definitionForm.orderNum = 0;
    definitionForm.isSensitive = false;
    definitionForm.isInherited = true;
    definitionForm.isVisibleToClients = false;
    return;
  }

  definitionDialog.title = "编辑配置项";
  editingDefinitionId.value = row.definitionId;
  definitionForm.settingName = row.settingName;
  definitionForm.displayName = row.displayName || "";
  definitionForm.settingKey = row.settingKey;
  definitionForm.settingType = row.settingType || "string";
  definitionForm.settingValue = row.currentValue || "";
  definitionForm.defaultValue = row.defaultValue || "";
  definitionForm.description = row.description || "";
  definitionForm.allowedScopes = row.allowedScopes || "";
  definitionForm.orderNum = row.orderNum || 0;
  definitionForm.isSensitive = row.isSensitive;
  definitionForm.isInherited = row.isInherited;
  definitionForm.isVisibleToClients = row.isVisibleToClients;
}

async function submitDefinition() {
  if (!activeGroupId.value) {
    return;
  }

  await definitionFormRef.value.validate();

  const payload: SettingForm = {
    ...definitionForm,
    groupId: activeGroupId.value,
    scope: 0,
    scopeKey: undefined,
  };

  if (editingDefinitionId.value) {
    await SettingAPI.update(editingDefinitionId.value, payload);
  } else {
    await SettingAPI.create(payload);
  }

  ElMessage.success("配置项保存成功");
  resetDefinitionForm();
  await reloadAll();
}

async function removeDefinition(row: SettingResolvedItemVO) {
  await ElMessageBox.confirm(`确认删除配置项 ${row.settingKey} 吗？会删除其所有作用域值。`, "提示", {
    type: "warning",
  });

  await SettingAPI.deleteById(row.definitionId);
  ElMessage.success("删除成功");
  await reloadAll();
}

function resetDefinitionForm() {
  definitionDialog.visible = false;
  editingDefinitionId.value = undefined;
  definitionFormRef.value?.clearValidate();
}

function editGroup(row: SettingGroupVO) {
  groupEditingId.value = row.id;
  groupForm.groupName = row.groupName;
  groupForm.groupKey = row.groupKey;
  groupForm.description = row.description || "";
  groupForm.sort = row.sort;
}

async function submitGroup() {
  await groupFormRef.value.validate();
  const payload: SettingGroupForm = {
    ...groupForm,
  };

  if (groupEditingId.value) {
    await SettingAPI.updateGroup(groupEditingId.value, payload);
  } else {
    await SettingAPI.createGroup(payload);
  }

  ElMessage.success("分组保存成功");
  resetGroupForm();
  await reloadAll();
}

async function removeGroup(row: SettingGroupVO) {
  await ElMessageBox.confirm(`确认删除分组 ${row.groupName} 吗？`, "提示", {
    type: "warning",
  });

  await SettingAPI.deleteGroup(row.id);
  ElMessage.success("分组删除成功");
  await reloadAll();
}

function resetGroupForm() {
  groupEditingId.value = undefined;
  groupForm.groupName = "";
  groupForm.groupKey = "";
  groupForm.description = "";
  groupForm.sort = 0;
  groupFormRef.value?.clearValidate();
}

onMounted(async () => {
  await reloadAll();
});
</script>
