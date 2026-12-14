<template>
  <div class="app-container">
    <el-tabs v-model="activeTab">
      <el-tab-pane label="客户端" name="clients">
        <div class="mb-4 flex gap-2">
          <el-input v-model="clientQuery.keyword" placeholder="ClientId/名称" clearable style="width: 240px" />
          <el-select v-model="clientQuery.isActive" clearable placeholder="状态" style="width: 140px">
            <el-option :value="true" label="启用" />
            <el-option :value="false" label="禁用" />
          </el-select>
          <el-button type="primary" icon="search" @click="loadClients">查询</el-button>
          <el-button type="success" icon="plus" @click="openClientDialog()">新增客户端</el-button>
        </div>

        <el-table v-loading="clientLoading" :data="clients" border>
          <el-table-column prop="clientId" label="ClientId" min-width="180" />
          <el-table-column prop="clientName" label="名称" min-width="180" />
          <el-table-column label="类型" width="120">
            <template #default="scope">{{ scope.row.clientType === 1 ? "Public" : "Confidential" }}</template>
          </el-table-column>
          <el-table-column prop="permissions" label="权限" min-width="260">
            <template #default="scope">{{ scope.row.permissions?.join(", ") }}</template>
          </el-table-column>
          <el-table-column prop="allowedScopes" label="AllowedScopes" min-width="220">
            <template #default="scope">{{ scope.row.allowedScopes?.join(", ") }}</template>
          </el-table-column>
          <el-table-column label="GrantTypes" min-width="220">
            <template #default="scope">
              <el-tag v-if="scope.row.allowAuthorizationCode" class="mr-1">auth_code</el-tag>
              <el-tag v-if="scope.row.allowClientCredentials" class="mr-1">client_credentials</el-tag>
              <el-tag v-if="scope.row.allowPassword" class="mr-1">password</el-tag>
              <el-tag v-if="scope.row.allowRefreshToken">refresh_token</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="TokenTTL" min-width="180">
            <template #default="scope">{{ scope.row.accessTokenLifetimeSeconds }} / {{ scope.row.refreshTokenLifetimeSeconds }}s</template>
          </el-table-column>
          <el-table-column label="状态" width="100">
            <template #default="scope">
              <el-tag :type="scope.row.isActive ? 'success' : 'info'">{{ scope.row.isActive ? "启用" : "禁用" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="240" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openClientDialog(scope.row)">编辑</el-button>
              <el-button type="warning" link size="small" @click="resetSecret(scope.row)">重置密钥</el-button>
              <el-button type="danger" link size="small" @click="deleteClient(scope.row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="Scope" name="scopes">
        <div class="mb-4 flex gap-2">
          <el-input v-model="scopeQuery.keyword" placeholder="Scope名称/显示名" clearable style="width: 260px" />
          <el-select v-model="scopeQuery.isEnabled" clearable placeholder="状态" style="width: 140px">
            <el-option :value="true" label="启用" />
            <el-option :value="false" label="禁用" />
          </el-select>
          <el-button type="primary" icon="search" @click="loadScopes">查询</el-button>
          <el-button type="success" icon="plus" @click="openScopeDialog()">新增 Scope</el-button>
        </div>

        <el-table v-loading="scopeLoading" :data="scopes" border>
          <el-table-column prop="name" label="Name" min-width="180" />
          <el-table-column prop="displayName" label="显示名" min-width="180" />
          <el-table-column prop="description" label="描述" min-width="220" />
          <el-table-column prop="resources" label="资源" min-width="220">
            <template #default="scope">{{ scope.row.resources?.join(", ") }}</template>
          </el-table-column>
          <el-table-column label="状态" width="100">
            <template #default="scope">
              <el-tag :type="scope.row.isEnabled ? 'success' : 'info'">{{ scope.row.isEnabled ? "启用" : "禁用" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="160" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openScopeDialog(scope.row)">编辑</el-button>
              <el-button type="danger" link size="small" @click="deleteScope(scope.row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>
    </el-tabs>

    <el-dialog v-model="clientDialog.visible" :title="clientDialog.title" width="680px" @close="resetClientForm">
      <el-form ref="clientFormRef" :model="clientForm" :rules="clientRules" label-width="120px">
        <el-form-item label="ClientId" prop="clientId"><el-input v-model="clientForm.clientId" :disabled="!!clientForm.id" /></el-form-item>
        <el-form-item label="名称" prop="clientName"><el-input v-model="clientForm.clientName" /></el-form-item>
        <el-form-item label="类型">
          <el-select v-model="clientForm.clientType" style="width: 100%">
            <el-option :value="0" label="Confidential" />
            <el-option :value="1" label="Public" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="clientForm.clientType === 0" label="ClientSecret">
          <el-input v-model="clientForm.clientSecret" type="password" show-password />
        </el-form-item>
        <el-form-item label="RedirectUris">
          <el-input v-model="clientRedirectUris" placeholder="逗号分隔" />
        </el-form-item>
        <el-form-item label="PostLogoutUris">
          <el-input v-model="clientPostLogoutUris" placeholder="逗号分隔" />
        </el-form-item>
        <el-form-item label="Permissions">
          <el-input v-model="clientPermissions" placeholder="逗号分隔" />
        </el-form-item>
        <el-form-item label="AllowedScopes">
          <el-select v-model="clientAllowedScopes" multiple filterable collapse-tags style="width: 100%">
            <el-option v-for="item in scopes" :key="item.name" :label="`${item.displayName} (${item.name})`" :value="item.name" />
          </el-select>
        </el-form-item>
        <el-form-item label="GrantTypes">
          <div class="flex gap-3">
            <el-checkbox v-model="clientForm.allowAuthorizationCode">auth_code</el-checkbox>
            <el-checkbox v-model="clientForm.allowClientCredentials">client_credentials</el-checkbox>
            <el-checkbox v-model="clientForm.allowPassword">password</el-checkbox>
            <el-checkbox v-model="clientForm.allowRefreshToken">refresh_token</el-checkbox>
          </div>
        </el-form-item>
        <el-form-item label="AccessTTL(s)">
          <el-input-number v-model="clientForm.accessTokenLifetimeSeconds" :min="300" :max="86400" />
        </el-form-item>
        <el-form-item label="RefreshTTL(s)">
          <el-input-number v-model="clientForm.refreshTokenLifetimeSeconds" :min="600" :max="7776000" />
        </el-form-item>
        <el-form-item label="启用"><el-switch v-model="clientForm.isActive" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitClient">保存</el-button>
        <el-button @click="resetClientForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="scopeDialog.visible" :title="scopeDialog.title" width="620px" @close="resetScopeForm">
      <el-form ref="scopeFormRef" :model="scopeForm" :rules="scopeRules" label-width="100px">
        <el-form-item label="Name" prop="name"><el-input v-model="scopeForm.name" :disabled="!!scopeForm.id" /></el-form-item>
        <el-form-item label="显示名" prop="displayName"><el-input v-model="scopeForm.displayName" /></el-form-item>
        <el-form-item label="描述"><el-input v-model="scopeForm.description" type="textarea" :rows="2" /></el-form-item>
        <el-form-item label="资源"><el-input v-model="scopeResources" placeholder="逗号分隔" /></el-form-item>
        <el-form-item label="启用"><el-switch v-model="scopeForm.isEnabled" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitScope">保存</el-button>
        <el-button @click="resetScopeForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import OpenIddictAPI, {
  type OpenIddictClientQuery,
  type OpenIddictClientVO,
  type OpenIddictScopeQuery,
  type OpenIddictScopeVO,
  type UpsertOpenIddictClientForm,
  type UpsertOpenIddictScopeForm,
} from "@/api/system/openiddict.api";

defineOptions({
  name: "OpenIddictManagement",
  inheritAttrs: false,
});

const activeTab = ref("clients");

const clientLoading = ref(false);
const clients = ref<OpenIddictClientVO[]>([]);
const clientQuery = reactive<OpenIddictClientQuery>({});

const scopeLoading = ref(false);
const scopes = ref<OpenIddictScopeVO[]>([]);
const scopeQuery = reactive<OpenIddictScopeQuery>({});

const clientDialog = reactive({ visible: false, title: "新增客户端" });
const scopeDialog = reactive({ visible: false, title: "新增 Scope" });

const clientFormRef = ref();
const scopeFormRef = ref();

const clientRedirectUris = ref("");
const clientPostLogoutUris = ref("");
const clientPermissions = ref("");
const clientAllowedScopes = ref<string[]>([]);
const scopeResources = ref("");

const clientForm = reactive<UpsertOpenIddictClientForm>({
  clientId: "",
  clientName: "",
  clientSecret: "",
  clientType: 0,
  redirectUris: [],
  postLogoutRedirectUris: [],
  permissions: [],
  allowedScopes: [],
  allowAuthorizationCode: true,
  allowClientCredentials: false,
  allowPassword: false,
  allowRefreshToken: true,
  accessTokenLifetimeSeconds: 3600,
  refreshTokenLifetimeSeconds: 2592000,
  isActive: true,
});

const scopeForm = reactive<UpsertOpenIddictScopeForm>({
  name: "",
  displayName: "",
  description: "",
  resources: [],
  isEnabled: true,
});

const clientRules = reactive({
  clientId: [{ required: true, message: "请输入 ClientId", trigger: "blur" }],
  clientName: [{ required: true, message: "请输入名称", trigger: "blur" }],
});

const scopeRules = reactive({
  name: [{ required: true, message: "请输入 Name", trigger: "blur" }],
  displayName: [{ required: true, message: "请输入显示名", trigger: "blur" }],
});

function parseCsv(input: string) {
  return input
    .split(",")
    .map((x) => x.trim())
    .filter((x) => !!x);
}

async function loadClients() {
  clientLoading.value = true;
  try {
    clients.value = await OpenIddictAPI.getClients({
      keyword: clientQuery.keyword || undefined,
      isActive: clientQuery.isActive,
    });
  } finally {
    clientLoading.value = false;
  }
}

async function loadScopes() {
  scopeLoading.value = true;
  try {
    scopes.value = await OpenIddictAPI.getScopes({
      keyword: scopeQuery.keyword || undefined,
      isEnabled: scopeQuery.isEnabled,
    });
  } finally {
    scopeLoading.value = false;
  }
}

function openClientDialog(row?: OpenIddictClientVO) {
  clientDialog.visible = true;
  if (!row) {
    clientDialog.title = "新增客户端";
    Object.assign(clientForm, {
      id: undefined,
      clientId: "",
      clientName: "",
      clientSecret: "",
      clientType: 0,
      redirectUris: [],
      postLogoutRedirectUris: [],
      permissions: [],
      allowedScopes: [],
      allowAuthorizationCode: true,
      allowClientCredentials: false,
      allowPassword: false,
      allowRefreshToken: true,
      accessTokenLifetimeSeconds: 3600,
      refreshTokenLifetimeSeconds: 2592000,
      isActive: true,
    });
    clientRedirectUris.value = "";
    clientPostLogoutUris.value = "";
    clientPermissions.value = "";
    clientAllowedScopes.value = [];
    return;
  }

  clientDialog.title = "编辑客户端";
  Object.assign(clientForm, {
    id: row.id,
    clientId: row.clientId,
    clientName: row.clientName,
    clientSecret: "",
    clientType: row.clientType,
    redirectUris: row.redirectUris,
    postLogoutRedirectUris: row.postLogoutRedirectUris,
    permissions: row.permissions,
    allowedScopes: row.allowedScopes,
    allowAuthorizationCode: row.allowAuthorizationCode,
    allowClientCredentials: row.allowClientCredentials,
    allowPassword: row.allowPassword,
    allowRefreshToken: row.allowRefreshToken,
    accessTokenLifetimeSeconds: row.accessTokenLifetimeSeconds,
    refreshTokenLifetimeSeconds: row.refreshTokenLifetimeSeconds,
    isActive: row.isActive,
  });
  clientRedirectUris.value = row.redirectUris?.join(",") || "";
  clientPostLogoutUris.value = row.postLogoutRedirectUris?.join(",") || "";
  clientPermissions.value = row.permissions?.join(",") || "";
  clientAllowedScopes.value = row.allowedScopes || [];
}

async function submitClient() {
  await clientFormRef.value.validate();
  await OpenIddictAPI.upsertClient({
    ...clientForm,
    clientSecret: clientForm.clientSecret || undefined,
    redirectUris: parseCsv(clientRedirectUris.value),
    postLogoutRedirectUris: parseCsv(clientPostLogoutUris.value),
    permissions: parseCsv(clientPermissions.value),
    allowedScopes: clientAllowedScopes.value,
  });
  ElMessage.success("保存成功");
  resetClientForm();
  await loadClients();
}

async function deleteClient(row: OpenIddictClientVO) {
  await OpenIddictAPI.deleteClient(row.id);
  ElMessage.success("删除成功");
  await loadClients();
}

async function resetSecret(row: OpenIddictClientVO) {
  const secret = await OpenIddictAPI.resetClientSecret({ clientId: row.id, secretLength: 32 });
  ElMessageBox.alert(`新密钥：${secret}`, "密钥重置成功", { confirmButtonText: "确定" });
}

function resetClientForm() {
  clientDialog.visible = false;
  clientFormRef.value?.clearValidate();
}

function openScopeDialog(row?: OpenIddictScopeVO) {
  scopeDialog.visible = true;
  if (!row) {
    scopeDialog.title = "新增 Scope";
    Object.assign(scopeForm, {
      id: undefined,
      name: "",
      displayName: "",
      description: "",
      resources: [],
      isEnabled: true,
    });
    scopeResources.value = "";
    return;
  }

  scopeDialog.title = "编辑 Scope";
  Object.assign(scopeForm, {
    id: row.id,
    name: row.name,
    displayName: row.displayName,
    description: row.description,
    resources: row.resources,
    isEnabled: row.isEnabled,
  });
  scopeResources.value = row.resources?.join(",") || "";
}

async function submitScope() {
  await scopeFormRef.value.validate();
  await OpenIddictAPI.upsertScope({
    ...scopeForm,
    resources: parseCsv(scopeResources.value),
  });
  ElMessage.success("保存成功");
  resetScopeForm();
  await loadScopes();
}

async function deleteScope(row: OpenIddictScopeVO) {
  await OpenIddictAPI.deleteScope(row.id);
  ElMessage.success("删除成功");
  await loadScopes();
}

function resetScopeForm() {
  scopeDialog.visible = false;
  scopeFormRef.value?.clearValidate();
}

onMounted(async () => {
  await Promise.all([loadClients(), loadScopes()]);
});
</script>
