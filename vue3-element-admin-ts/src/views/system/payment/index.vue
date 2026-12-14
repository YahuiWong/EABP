<template>
  <div class="app-container">
    <el-tabs v-model="activeTab">
      <el-tab-pane label="支付方案" name="plans">
        <div class="mb-4 flex gap-2">
          <el-button type="success" icon="plus" @click="openPlanDialog()">新增方案</el-button>
          <el-button type="primary" icon="refresh" @click="loadPlans">刷新</el-button>
        </div>
        <el-table v-loading="planLoading" :data="plans" border>
          <el-table-column prop="code" label="Code" width="140" />
          <el-table-column prop="name" label="名称" min-width="160" />
          <el-table-column prop="amount" label="金额" width="110" />
          <el-table-column prop="currency" label="币种" width="100" />
          <el-table-column prop="billingCycle" label="周期" width="120" />
          <el-table-column prop="description" label="描述" min-width="180" />
          <el-table-column label="启用" width="90">
            <template #default="scope">
              <el-tag :type="scope.row.isEnabled ? 'success' : 'info'">{{ scope.row.isEnabled ? "是" : "否" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="160" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openPlanDialog(scope.row)">编辑</el-button>
              <el-button type="danger" link size="small" @click="deletePlan(scope.row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="支付请求" name="requests">
        <div class="mb-4 flex gap-2">
          <el-input v-model="requestQuery.keyword" placeholder="订单号/计划/Provider" clearable style="width: 260px" />
          <el-select v-model="requestQuery.status" clearable placeholder="状态" style="width: 150px">
            <el-option :value="0" label="Pending" />
            <el-option :value="1" label="Paid" />
            <el-option :value="2" label="Failed" />
            <el-option :value="3" label="Cancelled" />
            <el-option :value="4" label="Refunded" />
          </el-select>
          <el-button type="primary" icon="search" @click="loadRequests">查询</el-button>
          <el-button type="success" icon="plus" @click="openRequestDialog">创建请求</el-button>
        </div>
        <el-table v-loading="requestLoading" :data="requests" border>
          <el-table-column prop="orderNo" label="订单号" min-width="220" />
          <el-table-column prop="planCode" label="Plan" width="140" />
          <el-table-column prop="provider" label="Provider" width="120" />
          <el-table-column prop="amount" label="金额" width="100" />
          <el-table-column label="状态" width="110">
            <template #default="scope">
              <el-tag :type="statusTagType(scope.row.status)">{{ statusLabel(scope.row.status) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="externalTradeNo" label="外部交易号" min-width="180" />
          <el-table-column prop="creationTime" label="创建时间" min-width="180" />
          <el-table-column label="操作" width="220" fixed="right">
            <template #default="scope">
              <el-button type="success" link size="small" :disabled="scope.row.status === 1" @click="markPaid(scope.row)">标记支付成功</el-button>
              <el-button type="warning" link size="small" :disabled="scope.row.status === 1" @click="markFailed(scope.row)">标记支付失败</el-button>
              <el-button type="danger" link size="small" :disabled="scope.row.status === 1" @click="cancelRequest(scope.row)">取消</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="Webhook 日志" name="webhooks">
        <el-card shadow="never" class="mb-4">
          <el-form :inline="true" :model="webhookForm">
            <el-form-item label="Provider"><el-input v-model="webhookForm.provider" style="width: 180px" /></el-form-item>
            <el-form-item label="Event"><el-input v-model="webhookForm.eventName" style="width: 200px" /></el-form-item>
            <el-form-item label="TradeNo"><el-input v-model="webhookForm.externalTradeNo" style="width: 220px" /></el-form-item>
            <el-form-item label="OrderNo"><el-input v-model="webhookForm.orderNo" style="width: 220px" /></el-form-item>
            <el-form-item label="Timestamp"><el-input v-model="webhookForm.timestamp" style="width: 180px" /></el-form-item>
            <el-form-item label="Signature"><el-input v-model="webhookForm.signature" style="width: 260px" /></el-form-item>
            <el-form-item label="Success"><el-switch v-model="webhookForm.isSuccess" /></el-form-item>
            <el-form-item>
              <el-button type="primary" @click="sendWebhook">模拟Webhook</el-button>
              <el-button @click="loadWebhookLogs">刷新日志</el-button>
            </el-form-item>
          </el-form>
          <el-input v-model="webhookForm.payload" type="textarea" :rows="3" placeholder="Payload" />
        </el-card>

        <el-table v-loading="webhookLoading" :data="webhookLogs" border>
          <el-table-column prop="provider" label="Provider" width="140" />
          <el-table-column prop="eventName" label="Event" width="200" />
          <el-table-column prop="externalTradeNo" label="TradeNo" min-width="160" />
          <el-table-column prop="timestamp" label="Timestamp" min-width="130" />
          <el-table-column label="签名校验" width="100">
            <template #default="scope">
              <el-tag :type="scope.row.isSignatureValid ? 'success' : 'danger'">{{ scope.row.isSignatureValid ? "通过" : "失败" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="resultMessage" label="处理结果" min-width="180" />
          <el-table-column prop="creationTime" label="时间" min-width="180" />
        </el-table>
      </el-tab-pane>
    </el-tabs>

    <el-dialog v-model="planDialog.visible" :title="planDialog.title" width="560px" @close="resetPlanForm">
      <el-form ref="planFormRef" :model="planForm" :rules="planRules" label-width="90px">
        <el-form-item label="Code" prop="code">
          <el-input v-model="planForm.code" :disabled="planEditing" />
        </el-form-item>
        <el-form-item label="名称" prop="name"><el-input v-model="planForm.name" /></el-form-item>
        <el-form-item label="金额" prop="amount"><el-input-number v-model="planForm.amount" :min="0.01" /></el-form-item>
        <el-form-item label="币种"><el-input v-model="planForm.currency" /></el-form-item>
        <el-form-item label="周期"><el-input v-model="planForm.billingCycle" /></el-form-item>
        <el-form-item label="启用"><el-switch v-model="planForm.isEnabled" /></el-form-item>
        <el-form-item label="描述"><el-input v-model="planForm.description" type="textarea" :rows="2" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitPlan">保存</el-button>
        <el-button @click="resetPlanForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="requestDialog.visible" title="创建支付请求" width="560px" @close="resetRequestForm">
      <el-form ref="requestFormRef" :model="requestForm" :rules="requestRules" label-width="100px">
        <el-form-item label="支付方案" prop="planCode">
          <el-select v-model="requestForm.planCode" style="width: 100%">
            <el-option v-for="item in plans" :key="item.code" :label="`${item.name} (${item.code})`" :value="item.code" />
          </el-select>
        </el-form-item>
        <el-form-item label="金额"><el-input-number v-model="requestForm.amount" :min="0.01" /></el-form-item>
        <el-form-item label="币种"><el-input v-model="requestForm.currency" /></el-form-item>
        <el-form-item label="Provider"><el-input v-model="requestForm.provider" /></el-form-item>
        <el-form-item label="TenantId"><el-input v-model="requestForm.tenantId" /></el-form-item>
        <el-form-item label="UserId"><el-input v-model="requestForm.userId" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitRequest">创建</el-button>
        <el-button @click="resetRequestForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import PaymentAPI, {
  type ChangePaymentRequestStatusForm,
  type CreatePaymentRequestForm,
  type HandlePaymentWebhookForm,
  type PaymentPlanVO,
  type PaymentRequestVO,
  type PaymentWebhookLogVO,
  type UpsertPaymentPlanForm,
} from "@/api/system/payment.api";

defineOptions({
  name: "PaymentManagement",
  inheritAttrs: false,
});

const activeTab = ref("plans");

const plans = ref<PaymentPlanVO[]>([]);
const requests = ref<PaymentRequestVO[]>([]);
const webhookLogs = ref<PaymentWebhookLogVO[]>([]);

const planLoading = ref(false);
const requestLoading = ref(false);
const webhookLoading = ref(false);

const planFormRef = ref();
const requestFormRef = ref();
const planEditing = ref(false);

const planDialog = reactive({ visible: false, title: "新增支付方案" });
const requestDialog = reactive({ visible: false });

const planForm = reactive<UpsertPaymentPlanForm>({
  code: "",
  name: "",
  amount: 1,
  currency: "CNY",
  billingCycle: "Monthly",
  isEnabled: true,
  description: "",
});

const planRules = reactive({
  code: [{ required: true, message: "请输入 code", trigger: "blur" }],
  name: [{ required: true, message: "请输入名称", trigger: "blur" }],
  amount: [{ required: true, message: "请输入金额", trigger: "change" }],
});

const requestQuery = reactive({
  keyword: "",
  status: undefined as number | undefined,
});

const requestForm = reactive<CreatePaymentRequestForm>({
  planCode: "",
  amount: 1,
  currency: "CNY",
  provider: "Mock",
  tenantId: "",
  userId: "",
});

const requestRules = reactive({
  planCode: [{ required: true, message: "请选择支付方案", trigger: "change" }],
});

const webhookForm = reactive<HandlePaymentWebhookForm>({
  provider: "Mock",
  eventName: "payment.succeeded",
  externalTradeNo: "",
  signature: "",
  timestamp: "",
  payload: "{}",
  orderNo: "",
  isSuccess: true,
  message: "",
});

function statusLabel(status: number) {
  const mapping: Record<number, string> = {
    0: "Pending",
    1: "Paid",
    2: "Failed",
    3: "Cancelled",
    4: "Refunded",
  };
  return mapping[status] || String(status);
}

function statusTagType(status: number) {
  if (status === 1) return "success";
  if (status === 2) return "warning";
  if (status === 3 || status === 4) return "info";
  return "";
}

async function loadPlans() {
  planLoading.value = true;
  try {
    plans.value = await PaymentAPI.getPlans();
  } finally {
    planLoading.value = false;
  }
}

async function loadRequests() {
  requestLoading.value = true;
  try {
    requests.value = await PaymentAPI.getRequests({
      keyword: requestQuery.keyword || undefined,
      status: requestQuery.status,
    });
  } finally {
    requestLoading.value = false;
  }
}

async function loadWebhookLogs() {
  webhookLoading.value = true;
  try {
    webhookLogs.value = await PaymentAPI.getWebhookLogs();
  } finally {
    webhookLoading.value = false;
  }
}

function openPlanDialog(row?: PaymentPlanVO) {
  planDialog.visible = true;
  if (!row) {
    planDialog.title = "新增支付方案";
    planEditing.value = false;
    Object.assign(planForm, {
      id: undefined,
      code: "",
      name: "",
      amount: 1,
      currency: "CNY",
      billingCycle: "Monthly",
      isEnabled: true,
      description: "",
    });
    return;
  }

  planDialog.title = "编辑支付方案";
  planEditing.value = true;
  Object.assign(planForm, row);
}

async function submitPlan() {
  await planFormRef.value.validate();
  await PaymentAPI.upsertPlan({ ...planForm });
  ElMessage.success("保存成功");
  resetPlanForm();
  await loadPlans();
}

async function deletePlan(row: PaymentPlanVO) {
  await PaymentAPI.deletePlan(row.id);
  ElMessage.success("删除成功");
  await loadPlans();
}

function resetPlanForm() {
  planDialog.visible = false;
  planFormRef.value?.clearValidate();
}

function openRequestDialog() {
  requestDialog.visible = true;
  Object.assign(requestForm, {
    planCode: plans.value[0]?.code || "",
    amount: 1,
    currency: "CNY",
    provider: "Mock",
    tenantId: "",
    userId: "",
  });
}

async function submitRequest() {
  await requestFormRef.value.validate();
  await PaymentAPI.createRequest({
    planCode: requestForm.planCode,
    amount: requestForm.amount,
    currency: requestForm.currency,
    provider: requestForm.provider,
    tenantId: requestForm.tenantId || undefined,
    userId: requestForm.userId || undefined,
  });
  ElMessage.success("创建成功");
  resetRequestForm();
  await loadRequests();
}

function resetRequestForm() {
  requestDialog.visible = false;
  requestFormRef.value?.clearValidate();
}

async function markPaid(row: PaymentRequestVO) {
  const payload: ChangePaymentRequestStatusForm = {
    paymentRequestId: row.id,
    externalTradeNo: row.externalTradeNo,
  };
  await PaymentAPI.markPaid(payload);
  ElMessage.success("已标记成功");
  await loadRequests();
}

async function markFailed(row: PaymentRequestVO) {
  const { value } = await ElMessageBox.prompt("请输入失败原因", "标记支付失败", {
    inputValue: row.failReason || "",
    confirmButtonText: "确认",
    cancelButtonText: "取消",
  }).catch(() => ({ value: undefined }));

  if (value === undefined) {
    return;
  }

  await PaymentAPI.markFailed({
    paymentRequestId: row.id,
    reason: value,
    externalTradeNo: row.externalTradeNo,
  });
  ElMessage.success("已标记失败");
  await loadRequests();
}

async function cancelRequest(row: PaymentRequestVO) {
  await PaymentAPI.cancelRequest(row.id);
  ElMessage.success("已取消");
  await loadRequests();
}

async function sendWebhook() {
  await PaymentAPI.handleWebhook({
    provider: webhookForm.provider,
    eventName: webhookForm.eventName,
    externalTradeNo: webhookForm.externalTradeNo || undefined,
    signature: webhookForm.signature || undefined,
    timestamp: webhookForm.timestamp || undefined,
    payload: webhookForm.payload,
    orderNo: webhookForm.orderNo || undefined,
    isSuccess: webhookForm.isSuccess,
    message: webhookForm.message || undefined,
  });
  ElMessage.success("Webhook 处理成功");
  await loadWebhookLogs();
  await loadRequests();
}

onMounted(async () => {
  await Promise.all([loadPlans(), loadRequests(), loadWebhookLogs()]);
});
</script>
