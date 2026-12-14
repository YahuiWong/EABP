<template>
  <div class="app-container">
    <el-tabs v-model="activeTab">
      <el-tab-pane label="套餐管理" name="plan">
        <div class="mb-4 flex gap-2">
          <el-button type="success" icon="plus" @click="openPlanDialog()">新增套餐</el-button>
          <el-button type="primary" icon="refresh" @click="loadPlans">刷新</el-button>
        </div>
        <el-table v-loading="planLoading" :data="plans" border>
          <el-table-column prop="code" label="Code" width="140" />
          <el-table-column prop="name" label="名称" min-width="140" />
          <el-table-column prop="price" label="价格" width="100" />
          <el-table-column prop="billingCycle" label="周期" width="100" />
          <el-table-column prop="maxUsers" label="用户" width="90" />
          <el-table-column prop="maxStorageGb" label="存储(GB)" width="100" />
          <el-table-column prop="maxApiCalls" label="API调用" min-width="120" />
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

      <el-tab-pane label="订阅管理" name="subscription">
        <div class="mb-4 flex gap-2">
          <el-input v-model="subscriptionQueryTenantId" placeholder="TenantId(可选)" clearable style="width: 360px" />
          <el-button type="primary" icon="search" @click="loadSubscriptions">查询</el-button>
          <el-button type="success" icon="plus" @click="openSubscriptionDialog()">新增订阅</el-button>
        </div>
        <el-table v-loading="subscriptionLoading" :data="subscriptions" border>
          <el-table-column prop="tenantId" label="TenantId" min-width="240" />
          <el-table-column prop="planCode" label="PlanCode" width="120" />
          <el-table-column label="状态" width="100">
            <template #default="scope">
              <el-tag>{{ statusLabel(scope.row.status) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="startTime" label="开始时间" min-width="180" />
          <el-table-column prop="endTime" label="结束时间" min-width="180" />
          <el-table-column label="操作" width="180" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openSubscriptionDialog(scope.row)">编辑</el-button>
              <el-button type="warning" link size="small" @click="suspendSubscription(scope.row)">暂停</el-button>
              <el-button type="success" link size="small" @click="activateSubscription(scope.row)">启用</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="用量与配额" name="usage">
        <div class="mb-4 flex gap-2">
          <el-input v-model="usageForm.tenantId" placeholder="TenantId" style="width: 360px" />
          <el-input-number v-model="usageForm.usedUsers" :min="0" />
          <el-input-number v-model="usageForm.usedStorageGb" :min="0" />
          <el-input-number v-model="usageForm.usedApiCalls" :min="0" />
          <el-button type="primary" @click="reportUsage">上报用量</el-button>
          <el-button type="success" @click="loadQuota">查询配额</el-button>
        </div>
        <el-card v-if="quotaStatus" shadow="never">
          <el-descriptions title="配额状态" :column="2" border>
            <el-descriptions-item label="Plan">{{ quotaStatus.planCode }}</el-descriptions-item>
            <el-descriptions-item label="Users">{{ quotaStatus.usedUsers }}/{{ quotaStatus.maxUsers }}</el-descriptions-item>
            <el-descriptions-item label="Storage">{{ quotaStatus.usedStorageGb }}/{{ quotaStatus.maxStorageGb }}</el-descriptions-item>
            <el-descriptions-item label="API Calls">{{ quotaStatus.usedApiCalls }}/{{ quotaStatus.maxApiCalls }}</el-descriptions-item>
          </el-descriptions>
        </el-card>
      </el-tab-pane>

      <el-tab-pane label="账单记录" name="billing">
        <div class="mb-4 flex gap-2">
          <el-input v-model="billingQueryTenantId" placeholder="TenantId(可选)" clearable style="width: 360px" />
          <el-button type="primary" icon="search" @click="loadBillingRecords">查询</el-button>
        </div>
        <el-table v-loading="billingLoading" :data="billingRecords" border>
          <el-table-column prop="tenantId" label="TenantId" min-width="220" />
          <el-table-column prop="planCode" label="Plan" width="120" />
          <el-table-column prop="action" label="Action" width="140" />
          <el-table-column prop="amount" label="Amount" width="100" />
          <el-table-column prop="currency" label="Currency" width="100" />
          <el-table-column prop="billingPeriod" label="Period" width="120" />
          <el-table-column prop="creationTime" label="Time" min-width="180" />
        </el-table>
      </el-tab-pane>
    </el-tabs>

    <el-dialog v-model="planDialog.visible" :title="planDialog.title" width="640px" @close="resetPlanForm">
      <el-form ref="planFormRef" :model="planForm" :rules="planRules" label-width="100px">
        <el-form-item label="Code" prop="code">
          <el-input v-model="planForm.code" :disabled="planEditing" />
        </el-form-item>
        <el-form-item label="名称" prop="name"><el-input v-model="planForm.name" /></el-form-item>
        <el-form-item label="描述"><el-input v-model="planForm.description" type="textarea" :rows="2" /></el-form-item>
        <el-form-item label="价格" prop="price"><el-input-number v-model="planForm.price" :min="0" /></el-form-item>
        <el-form-item label="币种"><el-input v-model="planForm.currency" /></el-form-item>
        <el-form-item label="周期"><el-input v-model="planForm.billingCycle" /></el-form-item>
        <el-form-item label="用户上限"><el-input-number v-model="planForm.maxUsers" :min="1" /></el-form-item>
        <el-form-item label="存储上限"><el-input-number v-model="planForm.maxStorageGb" :min="1" /></el-form-item>
        <el-form-item label="API上限"><el-input-number v-model="planForm.maxApiCalls" :min="1" /></el-form-item>
        <el-form-item label="启用"><el-switch v-model="planForm.isEnabled" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitPlan">保存</el-button>
        <el-button @click="resetPlanForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="subscriptionDialog.visible" :title="subscriptionDialog.title" width="620px" @close="resetSubscriptionForm">
      <el-form ref="subscriptionFormRef" :model="subscriptionForm" :rules="subscriptionRules" label-width="100px">
        <el-form-item label="TenantId" prop="tenantId"><el-input v-model="subscriptionForm.tenantId" :disabled="subscriptionEditing" /></el-form-item>
        <el-form-item label="套餐" prop="planCode">
          <el-select v-model="subscriptionForm.planCode" style="width: 100%">
            <el-option v-for="item in plans" :key="item.code" :label="`${item.name} (${item.code})`" :value="item.code" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态"><el-select v-model="subscriptionForm.status" style="width: 100%">
          <el-option :value="0" label="Trialing" />
          <el-option :value="1" label="Active" />
          <el-option :value="2" label="Suspended" />
          <el-option :value="3" label="Cancelled" />
          <el-option :value="4" label="Expired" />
        </el-select></el-form-item>
        <el-form-item label="开始时间"><el-date-picker v-model="subscriptionForm.startTime" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss[Z]" style="width: 100%" /></el-form-item>
        <el-form-item label="结束时间"><el-date-picker v-model="subscriptionForm.endTime" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss[Z]" style="width: 100%" clearable /></el-form-item>
        <el-form-item label="自动续费"><el-switch v-model="subscriptionForm.autoRenew" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitSubscription">保存</el-button>
        <el-button @click="resetSubscriptionForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import SaasAPI, {
  type ChangeSubscriptionStatusForm,
  type ReportSaasUsageForm,
  type SaasBillingRecordVO,
  type SaasPlanVO,
  type SaasQuotaStatusVO,
  type SaasSubscriptionVO,
  type UpsertSaasPlanForm,
  type UpsertSaasSubscriptionForm,
} from "@/api/system/saas.api";

defineOptions({
  name: "SaasManagement",
  inheritAttrs: false,
});

const activeTab = ref("plan");

const planLoading = ref(false);
const plans = ref<SaasPlanVO[]>([]);
const planFormRef = ref();
const planEditing = ref(false);
const planDialog = reactive({ visible: false, title: "新增套餐" });
const planForm = reactive<UpsertSaasPlanForm>({
  code: "",
  name: "",
  description: "",
  price: 0,
  currency: "CNY",
  billingCycle: "Monthly",
  maxUsers: 10,
  maxStorageGb: 10,
  maxApiCalls: 100000,
  isEnabled: true,
});
const planRules = reactive({
  code: [{ required: true, message: "请输入 code", trigger: "blur" }],
  name: [{ required: true, message: "请输入名称", trigger: "blur" }],
});

const subscriptionLoading = ref(false);
const subscriptionQueryTenantId = ref("");
const subscriptions = ref<SaasSubscriptionVO[]>([]);
const subscriptionFormRef = ref();
const subscriptionEditing = ref(false);
const subscriptionDialog = reactive({ visible: false, title: "新增订阅" });
const subscriptionForm = reactive<UpsertSaasSubscriptionForm>({
  tenantId: "",
  planCode: "",
  status: 1,
  startTime: new Date().toISOString(),
  endTime: undefined,
  autoRenew: true,
});
const subscriptionRules = reactive({
  tenantId: [{ required: true, message: "请输入 tenantId", trigger: "blur" }],
  planCode: [{ required: true, message: "请选择套餐", trigger: "change" }],
});

const usageForm = reactive<ReportSaasUsageForm>({
  tenantId: "",
  usedUsers: 0,
  usedStorageGb: 0,
  usedApiCalls: 0,
});
const quotaStatus = ref<SaasQuotaStatusVO>();

const billingLoading = ref(false);
const billingQueryTenantId = ref("");
const billingRecords = ref<SaasBillingRecordVO[]>([]);

function statusLabel(value: number) {
  const mapping: Record<number, string> = {
    0: "Trialing",
    1: "Active",
    2: "Suspended",
    3: "Cancelled",
    4: "Expired",
  };
  return mapping[value] || String(value);
}

async function loadPlans() {
  planLoading.value = true;
  try {
    plans.value = await SaasAPI.getPlans();
  } finally {
    planLoading.value = false;
  }
}

function openPlanDialog(row?: SaasPlanVO) {
  planDialog.visible = true;
  if (!row) {
    planDialog.title = "新增套餐";
    planEditing.value = false;
    Object.assign(planForm, {
      code: "",
      name: "",
      description: "",
      price: 0,
      currency: "CNY",
      billingCycle: "Monthly",
      maxUsers: 10,
      maxStorageGb: 10,
      maxApiCalls: 100000,
      isEnabled: true,
    });
    return;
  }

  planDialog.title = "编辑套餐";
  planEditing.value = true;
  Object.assign(planForm, row);
}

async function submitPlan() {
  await planFormRef.value.validate();
  await SaasAPI.upsertPlan({ ...planForm });
  ElMessage.success("保存成功");
  resetPlanForm();
  await loadPlans();
}

async function deletePlan(row: SaasPlanVO) {
  await SaasAPI.deletePlan(row.code);
  ElMessage.success("删除成功");
  await loadPlans();
}

function resetPlanForm() {
  planDialog.visible = false;
  planFormRef.value?.clearValidate();
}

async function loadSubscriptions() {
  subscriptionLoading.value = true;
  try {
    subscriptions.value = await SaasAPI.getSubscriptions(subscriptionQueryTenantId.value || undefined);
  } finally {
    subscriptionLoading.value = false;
  }
}

function openSubscriptionDialog(row?: SaasSubscriptionVO) {
  subscriptionDialog.visible = true;
  if (!row) {
    subscriptionDialog.title = "新增订阅";
    subscriptionEditing.value = false;
    Object.assign(subscriptionForm, {
      tenantId: "",
      planCode: plans.value[0]?.code || "",
      status: 1,
      startTime: new Date().toISOString(),
      endTime: undefined,
      autoRenew: true,
    });
    return;
  }

  subscriptionDialog.title = "编辑订阅";
  subscriptionEditing.value = true;
  Object.assign(subscriptionForm, {
    tenantId: row.tenantId,
    planCode: row.planCode,
    status: row.status,
    startTime: row.startTime,
    endTime: row.endTime,
    autoRenew: row.autoRenew,
  });
}

async function submitSubscription() {
  await subscriptionFormRef.value.validate();
  await SaasAPI.upsertSubscription({ ...subscriptionForm });
  ElMessage.success("保存成功");
  resetSubscriptionForm();
  await loadSubscriptions();
  await loadBillingRecords();
}

async function changeStatus(tenantId: string, status: number) {
  const payload: ChangeSubscriptionStatusForm = { tenantId, status };
  await SaasAPI.changeSubscriptionStatus(payload);
  ElMessage.success("状态已更新");
  await loadSubscriptions();
  await loadBillingRecords();
}

async function suspendSubscription(row: SaasSubscriptionVO) {
  await changeStatus(row.tenantId, 2);
}

async function activateSubscription(row: SaasSubscriptionVO) {
  await changeStatus(row.tenantId, 1);
}

function resetSubscriptionForm() {
  subscriptionDialog.visible = false;
  subscriptionFormRef.value?.clearValidate();
}

async function reportUsage() {
  await SaasAPI.reportUsage({ ...usageForm });
  ElMessage.success("用量上报成功");
}

async function loadQuota() {
  quotaStatus.value = await SaasAPI.getQuotaStatus(usageForm.tenantId);
}

async function loadBillingRecords() {
  billingLoading.value = true;
  try {
    billingRecords.value = await SaasAPI.getBillingRecords(billingQueryTenantId.value || undefined);
  } finally {
    billingLoading.value = false;
  }
}

onMounted(async () => {
  await loadPlans();
  await loadSubscriptions();
  await loadBillingRecords();
});
</script>
