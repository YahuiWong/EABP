<template>
  <div class="app-container">
    <el-card shadow="never" class="mb-4">
      <template #header>
        <div class="flex items-center justify-between">
          <span>Tenant Management</span>
          <el-button type="primary" icon="refresh" @click="loadStatistics">刷新统计</el-button>
        </div>
      </template>

      <el-row :gutter="12">
        <el-col :xs="24" :md="8">
          <el-statistic title="总租户数" :value="statistics.totalCount" />
        </el-col>
        <el-col :xs="24" :md="8">
          <el-statistic title="活跃租户数" :value="statistics.activeCount" />
        </el-col>
        <el-col :xs="24" :md="8">
          <el-statistic title="当前租户" :value="currentTenantName" />
        </el-col>
      </el-row>
    </el-card>

    <el-card shadow="never" class="mb-4">
      <div class="text-sm text-gray-600">
        当前配置目标租户：
        <el-tag v-if="selectedTenant" type="success">{{ selectedTenant.name }} ({{ selectedTenant.id }})</el-tag>
        <el-tag v-else type="info">未选择</el-tag>
      </div>
    </el-card>

    <el-card shadow="never">
      <el-tabs v-model="activeTab">
        <el-tab-pane label="租户列表" name="tenant-list">
          <div class="search-bar">
            <el-form :inline="true">
              <el-form-item label="租户名">
                <el-input v-model="query.name" placeholder="请输入租户名称" clearable />
              </el-form-item>
              <el-form-item label="状态">
                <el-select v-model="activeFilter" placeholder="全部" style="width: 120px" clearable>
                  <el-option :value="true" label="启用" />
                  <el-option :value="false" label="停用" />
                </el-select>
              </el-form-item>
              <el-form-item>
                <el-button type="primary" icon="search" @click="handleQuery">查询</el-button>
                <el-button icon="refresh" @click="handleReset">重置</el-button>
                <el-button type="success" icon="plus" @click="openTenantDialog()">新增租户</el-button>
              </el-form-item>
            </el-form>
          </div>

          <el-table v-loading="loading" :data="rows" border>
            <el-table-column prop="name" label="租户名" min-width="180" />
            <el-table-column label="状态" width="120">
              <template #default="scope">
                <el-tag :type="scope.row.isActive ? 'success' : 'info'">
                  {{ scope.row.isActive ? "启用" : "停用" }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="description" label="描述" min-width="220" />
            <el-table-column prop="creationTime" label="创建时间" min-width="180" />
            <el-table-column label="操作" width="260" fixed="right">
              <template #default="scope">
                <el-button type="primary" link size="small" @click="openTenantDialog(scope.row)">编辑</el-button>
                <el-button type="danger" link size="small" @click="removeTenant(scope.row)">删除</el-button>
                <el-button type="success" link size="small" @click="pickTenant(scope.row)">配置</el-button>
              </template>
            </el-table-column>
          </el-table>

          <pagination
            v-if="total > 0"
            v-model:total="total"
            v-model:page="query.skipCount"
            v-model:limit="query.maxResultCount"
            @pagination="handleQuery"
          />
        </el-tab-pane>

        <el-tab-pane label="连接配置" name="connection-config">
          <template v-if="selectedTenant">
            <div class="search-bar">
              <el-form :inline="true">
                <el-form-item label="服务名">
                  <el-input v-model="connectionQuery.serviceName" placeholder="如：admin / cms" clearable />
                </el-form-item>
                <el-form-item label="连接名">
                  <el-input v-model="connectionQuery.connectionName" placeholder="如：IdentityManagement" clearable />
                </el-form-item>
                <el-form-item label="启用状态">
                  <el-select v-model="connectionEnabledFilter" placeholder="全部" style="width: 120px" clearable>
                    <el-option :value="true" label="启用" />
                    <el-option :value="false" label="停用" />
                  </el-select>
                </el-form-item>
                <el-form-item>
                  <el-button type="primary" @click="loadConnectionConfigs">查询</el-button>
                  <el-button @click="resetConnectionQuery">重置</el-button>
                  <el-button type="success" @click="openConnectionDialog()">新增连接</el-button>
                </el-form-item>
              </el-form>
            </div>

            <el-table v-loading="connectionLoading" :data="connectionRows" border>
              <el-table-column prop="serviceName" label="服务" min-width="120" />
              <el-table-column prop="connectionName" label="连接名" min-width="180" />
              <el-table-column prop="dbType" label="数据库类型" min-width="130" />
              <el-table-column label="连接字符串(脱敏)" min-width="260" show-overflow-tooltip>
                <template #default="scope">
                  {{ maskConnectionString(scope.row.connectionString) }}
                </template>
              </el-table-column>
              <el-table-column prop="isEnabled" label="状态" width="90">
                <template #default="scope">
                  <el-tag :type="scope.row.isEnabled ? 'success' : 'info'">{{ scope.row.isEnabled ? "启用" : "停用" }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="description" label="描述" min-width="180" />
              <el-table-column label="操作" width="180" fixed="right">
                <template #default="scope">
                  <el-button type="primary" link size="small" @click="openConnectionDialog(scope.row)">编辑</el-button>
                  <el-button type="danger" link size="small" @click="removeConnection(scope.row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </template>
          <el-empty v-else description="请先在租户列表中选择一个租户" />
        </el-tab-pane>

        <el-tab-pane label="运行时配置" name="runtime-option">
          <template v-if="selectedTenant">
            <div class="search-bar">
              <el-form :inline="true">
                <el-form-item label="配置组">
                  <el-input v-model="runtimeQuery.optionGroup" placeholder="如：Dictionary" clearable />
                </el-form-item>
                <el-form-item label="启用状态">
                  <el-select v-model="runtimeEnabledFilter" placeholder="全部" style="width: 120px" clearable>
                    <el-option :value="true" label="启用" />
                    <el-option :value="false" label="停用" />
                  </el-select>
                </el-form-item>
                <el-form-item>
                  <el-button type="primary" @click="loadRuntimeOptions">查询</el-button>
                  <el-button @click="resetRuntimeQuery">重置</el-button>
                  <el-button type="success" @click="openRuntimeDialog()">新增配置</el-button>
                </el-form-item>
              </el-form>
            </div>

            <el-table v-loading="runtimeLoading" :data="runtimeRows" border>
              <el-table-column prop="optionGroup" label="配置组" min-width="140" />
              <el-table-column prop="optionKey" label="配置键" min-width="180" />
              <el-table-column prop="optionValue" label="配置值" min-width="220" show-overflow-tooltip />
              <el-table-column prop="isEnabled" label="状态" width="90">
                <template #default="scope">
                  <el-tag :type="scope.row.isEnabled ? 'success' : 'info'">{{ scope.row.isEnabled ? "启用" : "停用" }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="description" label="描述" min-width="180" />
              <el-table-column label="操作" width="180" fixed="right">
                <template #default="scope">
                  <el-button type="primary" link size="small" @click="openRuntimeDialog(scope.row)">编辑</el-button>
                  <el-button type="danger" link size="small" @click="removeRuntime(scope.row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </template>
          <el-empty v-else description="请先在租户列表中选择一个租户" />
        </el-tab-pane>

        <el-tab-pane label="DbMigrator" name="db-migrator">
          <template v-if="selectedTenant">
            <el-form label-width="120px" :model="migrationForm" style="max-width: 780px" class="mb-4">
              <el-form-item label="目标服务">
                <el-input v-model="migrationForm.serviceName" placeholder="如：admin / cms" />
              </el-form-item>
              <el-form-item label="模式">
                <el-radio-group v-model="migrationForm.mode">
                  <el-radio-button label="All" />
                  <el-radio-button label="CodeFirst" />
                  <el-radio-button label="Script" />
                </el-radio-group>
              </el-form-item>
              <el-form-item label="目标版本">
                <el-input v-model="migrationForm.targetVersion" placeholder="可选，如：2026.03.10.1" />
              </el-form-item>
              <el-form-item label="模块列表">
                <el-input
                  v-model="migrationModulesText"
                  type="textarea"
                  :rows="3"
                  placeholder="可选，逗号分隔。如：IdentityManagement,SettingManagement"
                />
              </el-form-item>
              <el-form-item>
                <el-button type="primary" :loading="migrationSubmitting" @click="submitMigration">发起迁移请求</el-button>
              </el-form-item>
            </el-form>

            <div class="mb-4 flex items-center justify-between gap-3">
              <el-alert
                v-if="migrationValidation"
                :title="migrationValidation.message || (migrationValidation.isValid ? '连接可用' : '连接不可用')"
                :type="migrationValidation.isValid ? 'success' : 'error'"
                :closable="false"
                show-icon
              />
              <div class="flex items-center gap-2 whitespace-nowrap">
                <span class="text-sm text-gray-500">自动轮询</span>
                <el-switch v-model="autoPollMigration" />
              </div>
            </div>

            <el-divider content-position="left">迁移同步记录</el-divider>

            <div class="search-bar">
              <el-form :inline="true">
                <el-form-item label="服务名">
                  <el-input v-model="migrationRecordQuery.serviceName" placeholder="如：admin / cms" clearable />
                </el-form-item>
                <el-form-item label="状态">
                  <el-select v-model="migrationStatusFilter" placeholder="全部" style="width: 140px" clearable>
                    <el-option label="Pending" value="Pending" />
                    <el-option label="Running" value="Running" />
                    <el-option label="Succeeded" value="Succeeded" />
                    <el-option label="Failed" value="Failed" />
                  </el-select>
                </el-form-item>
                <el-form-item>
                  <el-button type="primary" @click="loadMigrationSyncRecords">查询</el-button>
                  <el-button @click="resetMigrationRecordQuery">重置</el-button>
                </el-form-item>
              </el-form>
            </div>

            <el-table v-loading="migrationRecordsLoading" :data="migrationRecords" border>
              <el-table-column prop="requestId" label="RequestId" min-width="280" show-overflow-tooltip />
              <el-table-column prop="serviceName" label="服务" min-width="100" />
              <el-table-column prop="mode" label="模式" min-width="100" />
              <el-table-column prop="status" label="状态" width="120">
                <template #default="scope">
                  <el-tag :type="migrationStatusTagType(scope.row.status)">{{ scope.row.status }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column prop="retryCount" label="重试次数" width="100" />
              <el-table-column prop="targetVersion" label="目标版本" min-width="140" />
              <el-table-column prop="currentVersion" label="当前版本" min-width="140" />
              <el-table-column label="最后错误" min-width="280" show-overflow-tooltip>
                <template #default="scope">
                  <el-text :type="scope.row.status === 'Failed' ? 'danger' : 'info'">
                    {{ scope.row.lastError || '-' }}
                  </el-text>
                </template>
              </el-table-column>
              <el-table-column prop="requestedAt" label="请求时间" min-width="180" />
              <el-table-column prop="completedAt" label="完成时间" min-width="180" />
              <el-table-column label="操作" width="180" fixed="right">
                <template #default="scope">
                  <el-button
                    type="warning"
                    link
                    size="small"
                    :disabled="scope.row.status === 'Succeeded'"
                    @click="retryMigration(scope.row)"
                  >
                    重试
                  </el-button>
                  <el-button
                    type="danger"
                    link
                    size="small"
                    :disabled="scope.row.status === 'Succeeded'"
                    @click="retryMigration(scope.row, true)"
                  >
                    强制重试
                  </el-button>
                </template>
              </el-table-column>
            </el-table>

            <pagination
              v-if="migrationRecordsTotal > 0"
              v-model:total="migrationRecordsTotal"
              v-model:page="migrationRecordQuery.skipCount"
              v-model:limit="migrationRecordQuery.maxResultCount"
              @pagination="loadMigrationSyncRecords"
            />
          </template>
          <el-empty v-else description="请先在租户列表中选择一个租户" />
        </el-tab-pane>
      </el-tabs>
    </el-card>

    <el-dialog v-model="tenantDialog.visible" :title="tenantDialog.title" width="560px" @close="resetTenantForm">
      <el-form ref="tenantFormRef" :model="tenantFormData" :rules="tenantRules" label-width="100px">
        <el-form-item label="租户名" prop="name">
          <el-input v-model="tenantFormData.name" />
        </el-form-item>
        <el-form-item label="状态">
          <el-switch v-model="tenantFormData.isActive" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="tenantFormData.description" type="textarea" :rows="3" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitTenant">保存</el-button>
        <el-button @click="resetTenantForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="connectionDialog.visible" :title="connectionDialog.title" width="680px" @close="resetConnectionForm">
      <el-form ref="connectionFormRef" :model="connectionFormData" :rules="connectionRules" label-width="120px">
        <el-form-item label="服务名">
          <el-input v-model="connectionFormData.serviceName" placeholder="如：admin / cms" />
        </el-form-item>
        <el-form-item label="连接名" prop="connectionName">
          <el-input v-model="connectionFormData.connectionName" placeholder="如：IdentityManagement" />
        </el-form-item>
        <el-form-item label="数据库类型">
          <el-select v-model="connectionFormData.dbType" style="width: 220px" clearable>
            <el-option v-for="item in dbTypes" :key="item" :label="item" :value="item" />
          </el-select>
        </el-form-item>
        <el-form-item label="连接字符串" prop="connectionString">
          <el-input v-model="connectionFormData.connectionString" type="textarea" :rows="4" />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="connectionFormData.isEnabled" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="connectionFormData.description" type="textarea" :rows="2" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitConnection">保存</el-button>
        <el-button @click="resetConnectionForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="runtimeDialog.visible" :title="runtimeDialog.title" width="680px" @close="resetRuntimeForm">
      <el-form ref="runtimeFormRef" :model="runtimeFormData" :rules="runtimeRules" label-width="120px">
        <el-form-item label="配置组" prop="optionGroup">
          <el-input v-model="runtimeFormData.optionGroup" />
        </el-form-item>
        <el-form-item label="配置键" prop="optionKey">
          <el-input v-model="runtimeFormData.optionKey" />
        </el-form-item>
        <el-form-item label="配置值" prop="optionValue">
          <el-input v-model="runtimeFormData.optionValue" type="textarea" :rows="4" />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="runtimeFormData.isEnabled" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="runtimeFormData.description" type="textarea" :rows="2" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitRuntime">保存</el-button>
        <el-button @click="resetRuntimeForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import TenantAPI, {
  type TenantConnectionConfigCreateForm,
  type TenantConnectionConfigUpdateForm,
  type TenantConnectionConfigVO,
  type TenantConnectionValidationVO,
  type TenantDbMigrationRequestForm,
  type TenantDbMigrationSyncRecordVO,
  type TenantForm,
  type TenantPageQuery,
  type TenantRuntimeOptionCreateForm,
  type TenantRuntimeOptionUpdateForm,
  type TenantRuntimeOptionVO,
  type TenantStatisticsVO,
  type TenantVO,
} from "@/api/system/tenant.api";
import { maskConnectionString } from "@/utils/secret";

defineOptions({
  name: "TenantManagement",
  inheritAttrs: false,
});

const dbTypes = ["Sqlite", "MySql", "SqlServer", "Oracle", "PostgreSQL"];

const activeTab = ref("tenant-list");
const loading = ref(false);
const total = ref(0);
const rows = ref<TenantVO[]>([]);
const tenantFormRef = ref();
const tenantEditingId = ref<string>();
const activeFilter = ref<boolean | undefined>(undefined);

const statistics = reactive<TenantStatisticsVO>({
  totalCount: 0,
  activeCount: 0,
});

const currentTenantName = ref("Host");

const query = reactive<TenantPageQuery>({
  skipCount: 1,
  maxResultCount: 10,
  name: "",
});

const tenantDialog = reactive({
  visible: false,
  title: "新增租户",
});

const tenantFormData = reactive<TenantForm>({
  name: "",
  isActive: true,
  description: "",
});

const tenantRules = reactive({
  name: [{ required: true, message: "请输入租户名", trigger: "blur" }],
});

const selectedTenant = ref<TenantVO>();

const connectionLoading = ref(false);
const connectionRows = ref<TenantConnectionConfigVO[]>([]);
const connectionEnabledFilter = ref<boolean | undefined>(undefined);
const connectionQuery = reactive({
  serviceName: "",
  connectionName: "",
});
const connectionDialog = reactive({
  visible: false,
  title: "新增连接",
});
const connectionFormRef = ref();
const connectionEditingId = ref<string>();
const connectionFormData = reactive<TenantConnectionConfigCreateForm>({
  tenantId: "",
  serviceName: "",
  connectionName: "",
  connectionString: "",
  dbType: "PostgreSQL",
  isEnabled: true,
  description: "",
});
const connectionRules = reactive({
  connectionName: [{ required: true, message: "请输入连接名", trigger: "blur" }],
  connectionString: [{ required: true, message: "请输入连接字符串", trigger: "blur" }],
});

const runtimeLoading = ref(false);
const runtimeRows = ref<TenantRuntimeOptionVO[]>([]);
const runtimeEnabledFilter = ref<boolean | undefined>(undefined);
const runtimeQuery = reactive({
  optionGroup: "",
});
const runtimeDialog = reactive({
  visible: false,
  title: "新增配置",
});
const runtimeFormRef = ref();
const runtimeEditingId = ref<string>();
const runtimeFormData = reactive<TenantRuntimeOptionCreateForm>({
  tenantId: "",
  optionGroup: "General",
  optionKey: "",
  optionValue: "",
  isEnabled: true,
  description: "",
});
const runtimeRules = reactive({
  optionGroup: [{ required: true, message: "请输入配置组", trigger: "blur" }],
  optionKey: [{ required: true, message: "请输入配置键", trigger: "blur" }],
  optionValue: [{ required: true, message: "请输入配置值", trigger: "blur" }],
});

const migrationForm = reactive<TenantDbMigrationRequestForm>({
  tenantId: "",
  serviceName: "",
  mode: "All",
  moduleNames: [],
  targetVersion: "",
});
const migrationModulesText = ref("");
const migrationSubmitting = ref(false);
const migrationRecordsLoading = ref(false);
const autoPollMigration = ref(true);
const migrationValidation = ref<TenantConnectionValidationVO | null>(null);
let migrationPollTimer: number | undefined;
const migrationRecordsTotal = ref(0);
const migrationStatusFilter = ref<"Pending" | "Running" | "Succeeded" | "Failed" | undefined>(undefined);
const migrationRecords = ref<TenantDbMigrationSyncRecordVO[]>([]);
const migrationRecordQuery = reactive({
  skipCount: 1,
  maxResultCount: 10,
  serviceName: "",
});

async function loadStatistics() {
  const [current, stats] = await Promise.all([TenantAPI.getCurrent(), TenantAPI.getStatistics()]);
  statistics.totalCount = stats.totalCount;
  statistics.activeCount = stats.activeCount;
  currentTenantName.value = current?.name || "Host";
}

async function handleQuery() {
  loading.value = true;
  try {
    query.isActive = activeFilter.value;
    const data = await TenantAPI.getPage(query);
    rows.value = data.items;
    total.value = data.totalCount;

    if (!selectedTenant.value && rows.value.length > 0) {
      selectedTenant.value = rows.value[0];
      await afterSelectTenant();
    }
  } finally {
    loading.value = false;
  }
}

async function handleReset() {
  query.name = "";
  activeFilter.value = undefined;
  query.skipCount = 1;
  await handleQuery();
}

function openTenantDialog(row?: TenantVO) {
  tenantDialog.visible = true;
  if (!row) {
    tenantDialog.title = "新增租户";
    tenantEditingId.value = undefined;
    tenantFormData.name = "";
    tenantFormData.isActive = true;
    tenantFormData.description = "";
    return;
  }

  tenantDialog.title = "编辑租户";
  tenantEditingId.value = row.id;
  tenantFormData.name = row.name;
  tenantFormData.isActive = row.isActive;
  tenantFormData.description = row.description || "";
}

async function submitTenant() {
  await tenantFormRef.value.validate();
  const payload: TenantForm = { ...tenantFormData };

  if (tenantEditingId.value) {
    await TenantAPI.update(tenantEditingId.value, payload);
  } else {
    await TenantAPI.create(payload);
  }

  ElMessage.success("保存成功");
  resetTenantForm();
  await Promise.all([handleQuery(), loadStatistics()]);
}

async function removeTenant(row: TenantVO) {
  await ElMessageBox.confirm(`确认删除租户 ${row.name} ?`, "提示", {
    type: "warning",
  });
  await TenantAPI.deleteById(row.id);
  ElMessage.success("删除成功");

  if (selectedTenant.value?.id === row.id) {
    selectedTenant.value = undefined;
    connectionRows.value = [];
    runtimeRows.value = [];
    migrationRecords.value = [];
    migrationRecordsTotal.value = 0;
  }

  await Promise.all([handleQuery(), loadStatistics()]);
}

function resetTenantForm() {
  tenantDialog.visible = false;
  tenantFormRef.value?.clearValidate();
}

async function pickTenant(row: TenantVO) {
  selectedTenant.value = row;
  await afterSelectTenant();
  ElMessage.success(`已切换配置租户：${row.name}`);
}

async function afterSelectTenant() {
  if (!selectedTenant.value) {
    return;
  }

  connectionFormData.tenantId = selectedTenant.value.id;
  runtimeFormData.tenantId = selectedTenant.value.id;
  migrationForm.tenantId = selectedTenant.value.id;

  await Promise.all([loadConnectionConfigs(), loadRuntimeOptions(), loadMigrationSyncRecords()]);
}

async function loadConnectionConfigs() {
  if (!selectedTenant.value) {
    return;
  }

  connectionLoading.value = true;
  try {
    const list = await TenantAPI.getConnectionConfigList({
      tenantId: selectedTenant.value.id,
      serviceName: connectionQuery.serviceName || undefined,
      connectionName: connectionQuery.connectionName || undefined,
      isEnabled: connectionEnabledFilter.value,
    });
    connectionRows.value = list;
  } finally {
    connectionLoading.value = false;
  }
}

function resetConnectionQuery() {
  connectionQuery.serviceName = "";
  connectionQuery.connectionName = "";
  connectionEnabledFilter.value = undefined;
  loadConnectionConfigs();
}

function openConnectionDialog(row?: TenantConnectionConfigVO) {
  if (!selectedTenant.value) {
    ElMessage.warning("请先选择租户");
    return;
  }

  connectionDialog.visible = true;
  connectionFormData.tenantId = selectedTenant.value.id;

  if (!row) {
    connectionDialog.title = "新增连接";
    connectionEditingId.value = undefined;
    connectionFormData.serviceName = "";
    connectionFormData.connectionName = "";
    connectionFormData.connectionString = "";
    connectionFormData.dbType = "PostgreSQL";
    connectionFormData.isEnabled = true;
    connectionFormData.description = "";
    return;
  }

  connectionDialog.title = "编辑连接";
  connectionEditingId.value = row.id;
  connectionFormData.serviceName = row.serviceName || "";
  connectionFormData.connectionName = row.connectionName;
  connectionFormData.connectionString = row.connectionString;
  connectionFormData.dbType = row.dbType || "";
  connectionFormData.isEnabled = row.isEnabled;
  connectionFormData.description = row.description || "";
}

async function submitConnection() {
  if (!selectedTenant.value) {
    return;
  }

  await connectionFormRef.value.validate();

  if (connectionEditingId.value) {
    const payload: TenantConnectionConfigUpdateForm = {
      serviceName: connectionFormData.serviceName || undefined,
      connectionName: connectionFormData.connectionName,
      connectionString: connectionFormData.connectionString,
      dbType: connectionFormData.dbType || undefined,
      isEnabled: connectionFormData.isEnabled,
      description: connectionFormData.description,
    };
    await TenantAPI.updateConnectionConfig(connectionEditingId.value, payload);
  } else {
    await TenantAPI.createConnectionConfig({
      ...connectionFormData,
      tenantId: selectedTenant.value.id,
      serviceName: connectionFormData.serviceName || undefined,
      dbType: connectionFormData.dbType || undefined,
    });
  }

  ElMessage.success("保存成功");
  resetConnectionForm();
  await loadConnectionConfigs();
}

async function removeConnection(row: TenantConnectionConfigVO) {
  await ElMessageBox.confirm(`确认删除连接 ${row.serviceName || "global"}/${row.connectionName} ?`, "提示", {
    type: "warning",
  });
  await TenantAPI.deleteConnectionConfig(row.id);
  ElMessage.success("删除成功");
  await loadConnectionConfigs();
}

function resetConnectionForm() {
  connectionDialog.visible = false;
  connectionFormRef.value?.clearValidate();
}

async function loadRuntimeOptions() {
  if (!selectedTenant.value) {
    return;
  }

  runtimeLoading.value = true;
  try {
    const list = await TenantAPI.getRuntimeOptionList({
      tenantId: selectedTenant.value.id,
      optionGroup: runtimeQuery.optionGroup || undefined,
      isEnabled: runtimeEnabledFilter.value,
    });
    runtimeRows.value = list;
  } finally {
    runtimeLoading.value = false;
  }
}

function resetRuntimeQuery() {
  runtimeQuery.optionGroup = "";
  runtimeEnabledFilter.value = undefined;
  loadRuntimeOptions();
}

function openRuntimeDialog(row?: TenantRuntimeOptionVO) {
  if (!selectedTenant.value) {
    ElMessage.warning("请先选择租户");
    return;
  }

  runtimeDialog.visible = true;
  runtimeFormData.tenantId = selectedTenant.value.id;

  if (!row) {
    runtimeDialog.title = "新增配置";
    runtimeEditingId.value = undefined;
    runtimeFormData.optionGroup = "General";
    runtimeFormData.optionKey = "";
    runtimeFormData.optionValue = "";
    runtimeFormData.isEnabled = true;
    runtimeFormData.description = "";
    return;
  }

  runtimeDialog.title = "编辑配置";
  runtimeEditingId.value = row.id;
  runtimeFormData.optionGroup = row.optionGroup;
  runtimeFormData.optionKey = row.optionKey;
  runtimeFormData.optionValue = row.optionValue;
  runtimeFormData.isEnabled = row.isEnabled;
  runtimeFormData.description = row.description || "";
}

async function submitRuntime() {
  if (!selectedTenant.value) {
    return;
  }

  await runtimeFormRef.value.validate();

  if (runtimeEditingId.value) {
    const payload: TenantRuntimeOptionUpdateForm = {
      optionGroup: runtimeFormData.optionGroup,
      optionKey: runtimeFormData.optionKey,
      optionValue: runtimeFormData.optionValue,
      isEnabled: runtimeFormData.isEnabled,
      description: runtimeFormData.description,
    };
    await TenantAPI.updateRuntimeOption(runtimeEditingId.value, payload);
  } else {
    await TenantAPI.createRuntimeOption({
      ...runtimeFormData,
      tenantId: selectedTenant.value.id,
    });
  }

  ElMessage.success("保存成功");
  resetRuntimeForm();
  await loadRuntimeOptions();
}

async function removeRuntime(row: TenantRuntimeOptionVO) {
  await ElMessageBox.confirm(`确认删除配置 ${row.optionGroup}:${row.optionKey} ?`, "提示", {
    type: "warning",
  });
  await TenantAPI.deleteRuntimeOption(row.id);
  ElMessage.success("删除成功");
  await loadRuntimeOptions();
}

function resetRuntimeForm() {
  runtimeDialog.visible = false;
  runtimeFormRef.value?.clearValidate();
}

async function submitMigration() {
  if (!selectedTenant.value) {
    return;
  }

  if (!migrationForm.serviceName) {
    ElMessage.warning("请输入目标服务名");
    return;
  }

  migrationSubmitting.value = true;
  try {
    migrationForm.tenantId = selectedTenant.value.id;
    migrationForm.moduleNames = migrationModulesText.value
      .split(",")
      .map((x) => x.trim())
      .filter(Boolean);

    const result = await TenantAPI.requestDbMigration({ ...migrationForm });
    ElMessage.success(`已提交迁移请求：${result.requestId}`);
    await loadMigrationSyncRecords();
  } finally {
    migrationSubmitting.value = false;
  }
}

async function loadMigrationSyncRecords() {
  if (!selectedTenant.value) {
    migrationRecords.value = [];
    migrationRecordsTotal.value = 0;
    migrationValidation.value = null;
    return;
  }

  migrationRecordsLoading.value = true;
  try {
    const data = await TenantAPI.getDbMigrationSyncRecordPage({
      tenantId: selectedTenant.value.id,
      serviceName: migrationRecordQuery.serviceName || undefined,
      status: migrationStatusFilter.value,
      skipCount: migrationRecordQuery.skipCount,
      maxResultCount: migrationRecordQuery.maxResultCount,
    });
    migrationRecords.value = data.items;
    migrationRecordsTotal.value = data.totalCount;
  } finally {
    migrationRecordsLoading.value = false;
  }
}

function resetMigrationRecordQuery() {
  migrationRecordQuery.skipCount = 1;
  migrationRecordQuery.serviceName = "";
  migrationStatusFilter.value = undefined;
  loadMigrationSyncRecords();
}

async function retryMigration(record: TenantDbMigrationSyncRecordVO, force = false) {
  if (!selectedTenant.value) {
    return;
  }

  migrationValidation.value = await TenantAPI.validateConnectionConfig({
    tenantId: selectedTenant.value.id,
    serviceName: record.serviceName,
    connectionName: "Default",
  });

  if (!migrationValidation.value.isValid) {
    await ElMessageBox.confirm(
      `当前连接校验失败：${migrationValidation.value.message || "未知错误"}。是否仍然继续提交重试？`,
      "连接校验失败",
      { type: "warning" },
    );
  }

  await ElMessageBox.confirm(
    `确认重试迁移请求 ${record.requestId} (${record.serviceName}) ?`,
    "提示",
    { type: "warning" },
  );
  const result = await TenantAPI.retryDbMigration({
    syncRecordId: record.id,
    force,
  });
  ElMessage.success(`已提交重试请求：${result.requestId}`);
  await loadMigrationSyncRecords();
}

function migrationStatusTagType(status: string): "success" | "warning" | "danger" | "info" {
  if (status === "Succeeded") {
    return "success";
  }
  if (status === "Running") {
    return "warning";
  }
  if (status === "Failed") {
    return "danger";
  }
  return "info";
}

function stopMigrationPolling() {
  if (migrationPollTimer !== undefined) {
    window.clearInterval(migrationPollTimer);
    migrationPollTimer = undefined;
  }
}

function startMigrationPolling() {
  stopMigrationPolling();
  if (!autoPollMigration.value || activeTab.value !== "db-migrator" || !selectedTenant.value) {
    return;
  }

  migrationPollTimer = window.setInterval(() => {
    void loadMigrationSyncRecords();
  }, 10000);
}

watch(activeTab, (value) => {
  if (value === "connection-config") {
    loadConnectionConfigs();
    stopMigrationPolling();
  }

  if (value === "runtime-option") {
    loadRuntimeOptions();
    stopMigrationPolling();
  }

  if (value === "db-migrator") {
    loadMigrationSyncRecords();
    startMigrationPolling();
  }
});

watch(autoPollMigration, () => {
  startMigrationPolling();
});

watch(selectedTenant, () => {
  if (activeTab.value === "db-migrator") {
    startMigrationPolling();
  }
});

onMounted(async () => {
  await Promise.all([loadStatistics(), handleQuery()]);
  startMigrationPolling();
});

onBeforeUnmount(() => {
  stopMigrationPolling();
});
</script>
