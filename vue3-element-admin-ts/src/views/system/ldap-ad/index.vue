<template>
  <div class="app-container">
    <el-card shadow="never">
      <template #header>
        <div class="flex items-center justify-between gap-3">
          <div>
            <div class="text-base font-600">LDAP / AD 目录认证</div>
            <div class="text-xs text-gray-500">第一批交付先收口目录认证配置面，后续再接真实认证链路。</div>
          </div>
          <div class="flex items-center gap-2">
            <el-tag :type="groupState.loaded ? 'success' : 'info'">
              {{ groupState.loaded ? "配置已加载" : "等待加载" }}
            </el-tag>
            <el-button :loading="loading" @click="loadSettings">刷新</el-button>
            <el-button :loading="testing" @click="handleTestConnection">测试连接</el-button>
            <el-button type="primary" :loading="saving" @click="handleSave">保存配置</el-button>
          </div>
        </div>
      </template>

      <el-alert
        type="info"
        :closable="false"
        show-icon
        title="当前仅完成目录配置面和稳定 contract，尚未接入真正的 LDAP/AD 登录校验。"
        class="mb-4"
      />
      <el-alert
        type="warning"
        :closable="false"
        show-icon
        title="当前连接测试在未填写绑定账号时只验证 TCP 可达性；填写绑定账号后会进一步验证 bind。"
        class="mb-4"
      />

      <el-form v-loading="loading" label-width="140px" class="max-w-900px">
        <el-form-item label="启用目录认证">
          <el-switch v-model="form.enabled" />
        </el-form-item>
        <el-form-item label="目录类型">
          <el-radio-group v-model="form.provider">
            <el-radio value="ldap">LDAP</el-radio>
            <el-radio value="ad">Active Directory</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="服务器地址">
          <el-input v-model="form.server" placeholder="例如：ldap://corp.example.com" />
        </el-form-item>
        <el-form-item label="端口">
          <el-input-number v-model="form.port" :min="1" :max="65535" controls-position="right" />
        </el-form-item>
        <el-form-item label="Base DN">
          <el-input v-model="form.baseDn" placeholder="dc=corp,dc=example,dc=com" />
        </el-form-item>
        <el-form-item label="搜索根 DN">
          <el-input v-model="form.searchBase" placeholder="ou=Users,dc=corp,dc=example,dc=com" />
        </el-form-item>
        <el-form-item label="绑定账号 DN">
          <el-input v-model="form.bindDn" placeholder="cn=admin,dc=corp,dc=example,dc=com" />
        </el-form-item>
        <el-form-item label="绑定密码">
          <el-input v-model="form.bindPassword" type="password" show-password placeholder="请输入目录绑定密码" />
        </el-form-item>
        <el-form-item label="用户过滤器">
          <el-input v-model="form.userFilter" placeholder="(uid={0}) 或 (sAMAccountName={0})" />
        </el-form-item>
        <el-form-item label="域标识">
          <el-input v-model="form.domain" placeholder="corp.example.com" />
        </el-form-item>
        <el-form-item label="自动创建本地用户">
          <el-switch v-model="form.autoCreateUser" />
        </el-form-item>
        <el-form-item label="默认角色编码">
          <el-input v-model="form.defaultRoleCode" placeholder="例如：admin / employee" />
        </el-form-item>
      </el-form>

      <el-divider />

      <div class="mb-4">
        <div class="text-sm font-600">目录用户搜索与映射预览</div>
        <div class="mt-1 text-xs text-gray-500">
          当前批次先交付“目录用户搜索 + 本地映射预览”，登录认证链路后续单开批次推进。
        </div>
      </div>

      <div class="mb-4 flex items-center gap-3">
        <el-input
          v-model="searchKeyword"
          placeholder="输入目录账号关键字，例如 ldapviewer"
          clearable
          style="max-width: 320px"
          @keyup.enter="handleSearchUsers"
        />
        <el-button type="primary" :loading="searching" @click="handleSearchUsers">搜索目录用户</el-button>
      </div>

      <el-table :data="searchResults" v-loading="searching" border>
        <el-table-column prop="account" label="目录账号" min-width="160" />
        <el-table-column prop="displayName" label="显示名称" min-width="160" />
        <el-table-column prop="email" label="邮箱" min-width="220" />
        <el-table-column prop="distinguishedName" label="DN" min-width="320" show-overflow-tooltip />
        <el-table-column label="映射状态" min-width="220">
          <template #default="{ row }">
            <el-tag :type="resolveMappingTagType(row.mappingStatus)">
              {{ resolveMappingLabel(row.mappingStatus) }}
            </el-tag>
            <div class="mt-1 text-xs text-gray-500">
              {{ row.mappingMessage }}
            </div>
          </template>
        </el-table-column>
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import LdapAdAPI, {
  LDAP_AD_GROUP_KEY,
  type LdapAdSettingItemVO,
  type LdapAdSearchUserVO,
  type LdapAdTestConnectionResult,
} from "@/api/system/ldap-ad.api";

defineOptions({
  name: "LdapAdManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const saving = ref(false);
const testing = ref(false);
const searching = ref(false);
const groupState = reactive({
  id: "",
  loaded: false,
});
const searchKeyword = ref("");
const searchResults = ref<LdapAdSearchUserVO[]>([]);

const form = reactive({
  enabled: false,
  provider: "ldap",
  server: "",
  port: 389,
  baseDn: "",
  searchBase: "",
  bindDn: "",
  bindPassword: "",
  userFilter: "(uid={0})",
  domain: "",
  autoCreateUser: true,
  defaultRoleCode: "",
});

const keyToFormField: Record<string, keyof typeof form> = {
  "directory.auth.enabled": "enabled",
  "directory.auth.provider": "provider",
  "directory.auth.server": "server",
  "directory.auth.port": "port",
  "directory.auth.baseDn": "baseDn",
  "directory.auth.searchBase": "searchBase",
  "directory.auth.bindDn": "bindDn",
  "directory.auth.bindPassword": "bindPassword",
  "directory.auth.userFilter": "userFilter",
  "directory.auth.domain": "domain",
  "directory.auth.autoCreateUser": "autoCreateUser",
  "directory.auth.defaultRoleCode": "defaultRoleCode",
};

function normalizeValue(item: LdapAdSettingItemVO) {
  const raw = item.currentValue ?? item.effectiveValue ?? item.defaultValue ?? "";
  if (item.settingKey === "directory.auth.enabled" || item.settingKey === "directory.auth.autoCreateUser") {
    return raw === "true";
  }
  if (item.settingKey === "directory.auth.port") {
    return Number(raw || 389);
  }
  return raw;
}

async function loadSettings() {
  loading.value = true;
  try {
    const tabs = await LdapAdAPI.getGroupTabs();
    const group = tabs.find((item) => item.groupKey === LDAP_AD_GROUP_KEY);
    if (!group) {
      throw new Error("LDAP/AD setting group not found");
    }

    groupState.id = group.id;
    const resolved = await LdapAdAPI.getSettings(group.id);
    for (const item of resolved.items) {
      const field = keyToFormField[item.settingKey];
      if (!field) continue;
      form[field] = normalizeValue(item) as never;
    }
    groupState.loaded = true;
  } finally {
    loading.value = false;
  }
}

async function handleSave() {
  if (!groupState.id) {
    await loadSettings();
  }

  saving.value = true;
  try {
    await LdapAdAPI.saveSettings(groupState.id, [
      { settingKey: "directory.auth.enabled", settingValue: String(form.enabled) },
      { settingKey: "directory.auth.provider", settingValue: form.provider },
      { settingKey: "directory.auth.server", settingValue: form.server.trim() },
      { settingKey: "directory.auth.port", settingValue: String(form.port || 389) },
      { settingKey: "directory.auth.baseDn", settingValue: form.baseDn.trim() },
      { settingKey: "directory.auth.searchBase", settingValue: form.searchBase.trim() },
      { settingKey: "directory.auth.bindDn", settingValue: form.bindDn.trim() },
      { settingKey: "directory.auth.bindPassword", settingValue: form.bindPassword },
      { settingKey: "directory.auth.userFilter", settingValue: form.userFilter.trim() },
      { settingKey: "directory.auth.domain", settingValue: form.domain.trim() },
      { settingKey: "directory.auth.autoCreateUser", settingValue: String(form.autoCreateUser) },
      { settingKey: "directory.auth.defaultRoleCode", settingValue: form.defaultRoleCode.trim() },
    ]);
    ElMessage.success("LDAP/AD 配置已保存");
    await loadSettings();
  } finally {
    saving.value = false;
  }
}

function buildConnectionPayload() {
  return {
    provider: form.provider,
    server: form.server.trim(),
    port: Number(form.port || 389),
    domain: form.domain.trim(),
    bindDn: form.bindDn.trim(),
    bindPassword: form.bindPassword,
  };
}

function notifyConnectionResult(result: LdapAdTestConnectionResult) {
  if (result.isReachable && (result.isBindValidated || !form.bindDn.trim())) {
    ElMessage.success(result.message || `已连通 ${result.resolvedHost}:${result.port}`);
    return;
  }

  ElMessage.warning(result.message || `无法连通 ${result.resolvedHost}:${result.port}`);
}

async function handleTestConnection() {
  testing.value = true;
  try {
    const result = await LdapAdAPI.testConnection(buildConnectionPayload());
    notifyConnectionResult(result);
  } finally {
    testing.value = false;
  }
}

async function handleSearchUsers() {
  if (!searchKeyword.value.trim()) {
    ElMessage.warning("请输入目录搜索关键字");
    return;
  }

  searching.value = true;
  try {
    searchResults.value = await LdapAdAPI.searchUsers({
      keyword: searchKeyword.value.trim(),
      maxResultCount: 10,
    });
    ElMessage.success(`已返回 ${searchResults.value.length} 条目录用户`);
  } finally {
    searching.value = false;
  }
}

function resolveMappingTagType(status: string) {
  if (status === "matched") {
    return "success";
  }
  if (status === "auto-create") {
    return "warning";
  }
  return "info";
}

function resolveMappingLabel(status: string) {
  if (status === "matched") {
    return "已匹配本地用户";
  }
  if (status === "auto-create") {
    return "自动创建";
  }
  return "未映射";
}

onMounted(() => {
  loadSettings();
});
</script>
