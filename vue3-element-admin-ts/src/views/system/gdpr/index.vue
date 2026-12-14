<template>
  <div class="app-container">
    <el-tabs v-model="activeTab" type="border-card">
      <!-- ==================== Tab 1: Consent History ==================== -->
      <el-tab-pane name="consents">
        <template #label>
          <span>同意记录</span>
        </template>

        <div class="search-bar">
          <el-form :inline="true" :model="consentQuery">
            <el-form-item label="用户ID">
              <el-input
                v-model="consentQuery.userId"
                placeholder="请输入用户ID"
                clearable
                style="width: 320px"
              />
            </el-form-item>
            <el-form-item>
              <el-button type="primary" icon="search" @click="loadConsents">搜索</el-button>
              <el-button icon="refresh" @click="handleResetConsentQuery">重置</el-button>
            </el-form-item>
          </el-form>
        </div>

        <el-table v-loading="consentLoading" :data="consentList" border stripe>
          <el-table-column prop="id" label="记录ID" width="120" />
          <el-table-column prop="userId" label="用户ID" min-width="180" show-overflow-tooltip />
          <el-table-column prop="purpose" label="同意目的" width="140">
            <template #default="{ row }">
              <el-tag :type="consentPurposeTagType(row.purpose)">
                {{ consentPurposeLabel(row.purpose) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="consentVersion" label="版本号" width="80" align="center" />
          <el-table-column prop="ipAddress" label="IP地址" width="140" show-overflow-tooltip />
          <el-table-column prop="consentTime" label="同意时间" width="180">
            <template #default="{ row }">
              {{ formatDateTime(row.consentTime) }}
            </template>
          </el-table-column>
          <el-table-column prop="expirationTime" label="过期时间" width="180">
            <template #default="{ row }">
              {{ row.expirationTime ? formatDateTime(row.expirationTime) : "-" }}
            </template>
          </el-table-column>
        </el-table>

        <el-empty v-if="!consentLoaded && !consentLoading" description="请输入用户ID查询同意记录" />
      </el-tab-pane>

      <!-- ==================== Tab 2: Data Requests (Art.15/Art.17) ==================== -->
      <el-tab-pane name="requests">
        <template #label>
          <span>数据请求</span>
        </template>

        <div class="mb-10px">
          <el-button type="primary" icon="download" @click="handleOpenRequestDialog('Export')">
            导出数据请求 (Art.15)
          </el-button>
          <el-button type="danger" icon="delete" @click="handleOpenRequestDialog('Erasure')">
            删除数据请求 (Art.17)
          </el-button>
        </div>

        <el-table v-loading="requestLoading" :data="requestDataList" border stripe>
          <el-table-column prop="id" label="请求ID" width="120" />
          <el-table-column prop="userId" label="用户ID" min-width="180" show-overflow-tooltip />
          <el-table-column prop="requestType" label="请求类型" width="120">
            <template #default="{ row }">
              <el-tag :type="requestDataTagType(row.requestType)">
                {{ requestDataLabel(row.requestType) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="status" label="状态" width="120">
            <template #default="{ row }">
              <el-tag :type="requestStatusTagType(row.status)">
                {{ requestStatusLabel(row.status) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="requestedTime" label="请求时间" width="180">
            <template #default="{ row }">
              {{ formatDateTime(row.requestedTime) }}
            </template>
          </el-table-column>
          <el-table-column prop="completedTime" label="完成时间" width="180">
            <template #default="{ row }">
              {{ row.completedTime ? formatDateTime(row.completedTime) : "-" }}
            </template>
          </el-table-column>
          <el-table-column prop="errorDetail" label="错误信息" min-width="200" show-overflow-tooltip />
          <el-table-column label="操作" fixed="right" width="160">
            <template #default="{ row }">
              <el-button
                v-if="row.status === 'Completed'"
                type="success"
                link
                size="small"
                icon="download"
                @click="handleDownloadExport(row)"
              >
                下载导出
              </el-button>
              <el-button
                type="primary"
                link
                size="small"
                icon="refresh"
                @click="handleRefreshRequestStatus(row.id)"
              >
                刷新状态
              </el-button>
            </template>
          </el-table-column>
        </el-table>

        <el-empty v-if="!requestLoaded && !requestLoading" description="暂无数据请求记录" />
      </el-tab-pane>

      <!-- ==================== Tab 3: Retention Policies ==================== -->
      <el-tab-pane name="policies">
        <template #label>
          <span>保留策略</span>
        </template>

        <div class="mb-10px">
          <el-button type="primary" icon="plus" @click="handleOpenPolicyDialog">
            新增策略
          </el-button>
        </div>

        <el-table v-loading="policyLoading" :data="policyList" border stripe>
          <el-table-column prop="categoryName" label="数据类别" width="180" />
          <el-table-column prop="retentionDays" label="保留天数" width="100" align="center" />
          <el-table-column prop="actionOnExpiry" label="到期操作" width="140">
            <template #default="{ row }">
              <el-tag :type="row.actionOnExpiry === 'Delete' ? 'danger' : row.actionOnExpiry === 'NeverPurge' ? 'warning' : ''">
                {{ row.actionOnExpiry }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="isActive" label="是否启用" width="100" align="center">
            <template #default="{ row }">
              <el-tag :type="row.isActive ? 'success' : 'info'">
                {{ row.isActive ? "是" : "否" }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" fixed="right" width="160">
            <template #default="{ row }">
              <el-button type="primary" link size="small" icon="edit" @click="handleOpenPolicyDialog(row)">
                编辑
              </el-button>
            </template>
          </el-table-column>
        </el-table>

        <el-empty v-if="!policyLoaded && !policyLoading" description="暂无保留策略" />
      </el-tab-pane>
    </el-tabs>

    <!-- ==================== Data Request Dialog ==================== -->
    <el-dialog
      v-model="requestDialog.visible"
      :title="requestDialog.title"
      width="500px"
      @closed="resetRequestForm"
    >
      <el-form ref="requestFormRef" :model="requestFormData" :rules="requestRules" label-width="100px">
        <el-form-item label="请求类型" prop="requestType">
          <el-radio-group v-model="requestFormData.requestType">
            <el-radio-button value="Export">导出数据 (Art.15)</el-radio-button>
            <el-radio-button value="Erasure">删除数据 (Art.17)</el-radio-button>
          </el-radio-group>
        </el-form-item>
        <el-alert
          v-if="requestFormData.requestType === 'Export'"
          title="导出请求将收集您在该平台的所有个人数据并生成 JSON 文件，处理完成后即可下载。"
          type="info"
          :closable="false"
          show-icon
        />
        <el-alert
          v-else
          title="删除请求将永久匿名化您的个人数据（包括登录日志、聊天记录等），此操作不可撤销。"
          type="warning"
          :closable="false"
          show-icon
        />
      </el-form>

      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="submitDataRequest">提交请求</el-button>
          <el-button @click="requestDialog.visible = false">取消</el-button>
        </div>
      </template>
    </el-dialog>

    <!-- ==================== Retention Policy Dialog ==================== -->
    <el-dialog
      v-model="policyDialog.visible"
      :title="policyDialog.title"
      width="500px"
      @closed="resetPolicyForm"
    >
      <el-form ref="policyFormRef" :model="policyFormData" :rules="policyRules" label-width="120px">
        <el-form-item label="数据类别" prop="categoryName">
          <el-input v-model="policyFormData.categoryName" placeholder="如：LoginLog, AuditEvent" />
        </el-form-item>
        <el-form-item label="保留天数" prop="retentionDays">
          <el-input-number
            v-model="policyFormData.retentionDays"
            :min="-1"
            :max="99999"
            controls-position="right"
            style="width: 150px"
          />
          <span class="form-tip">-1 表示永久保留</span>
        </el-form-item>
        <el-form-item label="到期操作" prop="actionOnExpiry">
          <el-select v-model="policyFormData.actionOnExpiry" placeholder="选择操作">
            <el-option label="匿名化 (Anonymize)" value="Anonymize" />
            <el-option label="删除 (Delete)" value="Delete" />
            <el-option label="永久保留 (NeverPurge)" value="NeverPurge" />
          </el-select>
        </el-form-item>
      </el-form>

      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="submitPolicy">确定</el-button>
          <el-button @click="policyDialog.visible = false">取消</el-button>
        </div>
      </template>
    </el-dialog>

    <!-- ==================== Request Status Dialog ==================== -->
    <el-dialog v-model="statusDialog.visible" title="数据请求状态" width="600px">
      <el-descriptions :column="1" border v-if="statusDialog.request">
        <el-descriptions-item label="请求ID">{{ statusDialog.request.id }}</el-descriptions-item>
        <el-descriptions-item label="用户ID">{{ statusDialog.request.userId }}</el-descriptions-item>
        <el-descriptions-item label="请求类型">
          <el-tag :type="requestDataTagType(statusDialog.request.requestType)">
            {{ requestDataLabel(statusDialog.request.requestType) }}
          </el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="requestStatusTagType(statusDialog.request.status)">
            {{ requestStatusLabel(statusDialog.request.status) }}
          </el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="请求时间">{{ formatDateTime(statusDialog.request.requestedTime) }}</el-descriptions-item>
        <el-descriptions-item label="完成时间" v-if="statusDialog.request.completedTime">
          {{ formatDateTime(statusDialog.request.completedTime) }}
        </el-descriptions-item>
        <el-descriptions-item label="错误信息" v-if="statusDialog.request.errorDetail">
          {{ statusDialog.request.errorDetail }}
        </el-descriptions-item>
      </el-descriptions>
      <template #footer>
        <div class="dialog-footer">
          <el-button @click="statusDialog.visible = false">取消</el-button>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
defineOptions({
  name: "Gdpr",
  inheritAttrs: false,
});

import { ElMessage, ElMessageBox } from "element-plus";
import GdprAPI, {
  type ConsentVO,
  type DataRequestVO,
  type RetentionPolicyVO,
} from "@/api/system/gdpr.api";

// ============================================================================
// State
// ============================================================================

const activeTab = ref("consents");

// --- Consents ---
const consentLoading = ref(false);
const consentLoaded = ref(false);
const consentList = ref<ConsentVO[]>([]);
const consentQuery = reactive({ userId: "" });

// --- Data Requests ---
const requestLoading = ref(false);
const requestLoaded = ref(false);
const requestDataList = ref<DataRequestVO[]>([]);

const requestDialog = reactive({ visible: false, title: "" });
const requestFormRef = ref();
const requestFormData = reactive({ requestType: "Export" });
const requestRules = {};

// --- Retention Policies ---
const policyLoading = ref(false);
const policyLoaded = ref(false);
const policyList = ref<RetentionPolicyVO[]>([]);

const policyDialog = reactive({ visible: false, title: "" });
const policyFormRef = ref();
const policyFormData = reactive({
  categoryName: "",
  retentionDays: 90,
  actionOnExpiry: "Anonymize",
});
const policyRules = reactive({
  categoryName: [{ required: true, message: "数据类别不能为空", trigger: "blur" }],
  retentionDays: [{ required: true, message: "保留天数不能为空", trigger: "blur" }],
  actionOnExpiry: [{ required: true, message: "到期操作不能为空", trigger: "change" }],
});

// --- Status Dialog ---
const statusDialog = reactive({ visible: false, request: null as DataRequestVO | null });

// ============================================================================
// Consent handlers
// ============================================================================

function loadConsents() {
  if (!consentQuery.userId.trim()) {
    ElMessage.warning("请输入用户ID");
    return;
  }
  consentLoading.value = true;
  consentLoaded.value = true;
  GdprAPI.getConsents(consentQuery.userId.trim())
    .then((data) => {
      consentList.value = data;
    })
    .catch(() => {
      consentList.value = [];
    })
    .finally(() => {
      consentLoading.value = false;
    });
}

function handleResetConsentQuery() {
  consentQuery.userId = "";
  consentList.value = [];
  consentLoaded.value = false;
}

// ============================================================================
// Data Request handlers
// ============================================================================

function loadRequests() {
  // For now, show a placeholder — real API needs userId filter on backend
  // The current backend requires a requestId for status queries.
  // We'll display recent requests if we had a list endpoint; use a placeholder.
  requestLoaded.value = true;
}

function handleOpenRequestDialog(type: string) {
  requestDialog.title = type === "Export" ? "提交导出数据请求 (Art.15)" : "提交数据删除请求 (Art.17)";
  requestFormData.requestType = type;
  requestDialog.visible = true;
}

function submitDataRequest() {
  requestFormRef.value.validate((valid: boolean) => {
    if (!valid) return;

    ElMessageBox.confirm(
      `确认提交${requestFormData.requestType === "Export" ? "数据导出" : "数据删除"}请求？`,
      "确认",
      { confirmButtonText: "确定", cancelButtonText: "取消", type: "warning" }
    ).then(() => {
      requestLoading.value = true;
      GdprAPI.submitDataRequest({ requestType: requestFormData.requestType })
        .then((data) => {
          ElMessage.success("请求已提交，请等待处理");
          requestDialog.visible = false;
          // Show status dialog with the new request
          statusDialog.request = data;
          statusDialog.visible = true;
        })
        .catch((err) => {
          ElMessage.error(err?.message || "提交请求失败");
        })
        .finally(() => {
          requestLoading.value = false;
        });
    });
  });
}

function handleRefreshRequestStatus(requestId: string) {
  GdprAPI.getDataRequestStatus(requestId).then((data) => {
    statusDialog.request = data;
    statusDialog.visible = true;
    // Update the list row if it exists
    const idx = requestDataList.value.findIndex((r) => r.id === requestId);
    if (idx !== -1) {
      Object.assign(requestDataList.value[idx], data);
    }
  });
}

function handleDownloadExport(row: DataRequestVO) {
  GdprAPI.getExportDownloadInfo(row.id).then((info) => {
    // Create a temporary download link for the blob
    GdprAPI.downloadExport(row.id).then((blob: Blob) => {
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = info.fileName || "gdpr-export.json";
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      window.URL.revokeObjectURL(url);
      ElMessage.success("下载成功");
    });
  });
}

function resetRequestForm() {
  requestFormData.requestType = "Export";
}

// ============================================================================
// Retention Policy handlers
// ============================================================================

function loadPolicies() {
  policyLoading.value = true;
  policyLoaded.value = true;
  GdprAPI.getRetentionPolicies()
    .then((data) => {
      policyList.value = data;
    })
    .catch(() => {
      policyList.value = [];
    })
    .finally(() => {
      policyLoading.value = false;
    });
}

function handleOpenPolicyDialog(row?: RetentionPolicyVO) {
  if (row) {
    policyDialog.title = "编辑保留策略";
    Object.assign(policyFormData, row);
  } else {
    policyDialog.title = "新增保留策略";
    resetPolicyForm();
  }
  policyDialog.visible = true;
}

function submitPolicy() {
  policyFormRef.value.validate((valid: boolean) => {
    if (!valid) return;

    loading.value = true;
    GdprAPI.configureRetentionPolicy({ ...policyFormData })
      .then(() => {
        ElMessage.success("保存成功");
        policyDialog.visible = false;
        loadPolicies();
      })
      .catch((err) => {
        ElMessage.error(err?.message || "保存失败");
      })
      .finally(() => {
        loading.value = false;
      });
  });
}

function resetPolicyForm() {
  policyFormData.categoryName = "";
  policyFormData.retentionDays = 90;
  policyFormData.actionOnExpiry = "Anonymize";
}

// ============================================================================
// Helpers / Formatters
// ============================================================================

const loading = ref(false);

function formatDateTime(time?: string | Date): string {
  if (!time) return "-";
  return new Date(time).toLocaleString("zh-CN");
}

// Consent purpose helpers
function consentPurposeLabel(purpose: string): string {
  const map: Record<string, string> = {
    TermsOfService: "服务条款",
    PrivacyPolicy: "隐私政策",
    Marketing: "营销推广",
  };
  return map[purpose] || purpose;
}

function consentPurposeTagType(purpose: string): "" | "success" | "warning" | "info" {
  const map: Record<string, "" | "success" | "warning" | "info"> = {
    TermsOfService: "success",
    PrivacyPolicy: "",
    Marketing: "warning",
  };
  return map[purpose] || "";
}

// Data request type helpers
function requestDataLabel(type: string): string {
  return type === "Export" ? "数据导出" : "数据删除";
}

function requestDataTagType(type: string): "" | "danger" {
  return type === "Export" ? "" : "danger";
}

// Request status helpers
function requestStatusLabel(status: string): string {
  const map: Record<string, string> = {
    Pending: "待处理",
    Processing: "处理中",
    Completed: "已完成",
    Failed: "失败",
  };
  return map[status] || status;
}

function requestStatusTagType(status: string): "" | "success" | "warning" | "info" | "danger" {
  const map: Record<string, "" | "success" | "warning" | "info" | "danger"> = {
    Pending: "warning",
    Processing: "",
    Completed: "success",
    Failed: "danger",
  };
  return map[status] || "info";
}

// ============================================================================
// Lifecycle
// ============================================================================

onMounted(() => {
  loadPolicies();
});
</script>

<style scoped lang="scss">
.search-bar {
  margin-bottom: 16px;
}

.form-tip {
  margin-left: 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
