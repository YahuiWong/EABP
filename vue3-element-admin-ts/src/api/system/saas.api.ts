import request from "@/utils/request";

const SAAS_BASE_URL = "/api/app/saas-management";

const SaasAPI = {
  getPlans() {
    return request<any, SaasPlanVO[]>({
      url: `${SAAS_BASE_URL}/plans`,
      method: "get",
    });
  },

  upsertPlan(data: UpsertSaasPlanForm) {
    return request<any, SaasPlanVO>({
      url: `${SAAS_BASE_URL}/plans/upsert`,
      method: "post",
      data,
    });
  },

  deletePlan(code: string) {
    return request({
      url: `${SAAS_BASE_URL}/plans`,
      method: "delete",
      params: { code },
    });
  },

  getSubscriptions(tenantId?: string) {
    return request<any, SaasSubscriptionVO[]>({
      url: `${SAAS_BASE_URL}/subscriptions`,
      method: "get",
      params: { tenantId },
    });
  },

  upsertSubscription(data: UpsertSaasSubscriptionForm) {
    return request<any, SaasSubscriptionVO>({
      url: `${SAAS_BASE_URL}/subscriptions/upsert`,
      method: "post",
      data,
    });
  },

  changeSubscriptionStatus(data: ChangeSubscriptionStatusForm) {
    return request<any, SaasSubscriptionVO>({
      url: `${SAAS_BASE_URL}/subscriptions/status`,
      method: "post",
      data,
    });
  },

  reportUsage(data: ReportSaasUsageForm) {
    return request<any, SaasUsageVO>({
      url: `${SAAS_BASE_URL}/usages/report`,
      method: "post",
      data,
    });
  },

  getQuotaStatus(tenantId: string) {
    return request<any, SaasQuotaStatusVO>({
      url: `${SAAS_BASE_URL}/usages/quota/${tenantId}`,
      method: "get",
    });
  },

  getBillingRecords(tenantId?: string) {
    return request<any, SaasBillingRecordVO[]>({
      url: `${SAAS_BASE_URL}/billing-records`,
      method: "get",
      params: { tenantId },
    });
  },
};

export default SaasAPI;

export interface SaasPlanVO {
  id: string;
  code: string;
  name: string;
  description: string;
  price: number;
  currency: string;
  billingCycle: string;
  maxUsers: number;
  maxStorageGb: number;
  maxApiCalls: number;
  isEnabled: boolean;
  lastModificationTime: string;
}

export interface UpsertSaasPlanForm {
  code: string;
  name: string;
  description: string;
  price: number;
  currency: string;
  billingCycle: string;
  maxUsers: number;
  maxStorageGb: number;
  maxApiCalls: number;
  isEnabled: boolean;
}

export interface SaasSubscriptionVO {
  id: string;
  tenantId: string;
  planCode: string;
  status: number;
  startTime: string;
  endTime?: string;
  autoRenew: boolean;
  lastModificationTime: string;
}

export interface UpsertSaasSubscriptionForm {
  tenantId: string;
  planCode: string;
  status: number;
  startTime: string;
  endTime?: string;
  autoRenew: boolean;
}

export interface ChangeSubscriptionStatusForm {
  tenantId: string;
  status: number;
}

export interface ReportSaasUsageForm {
  tenantId: string;
  usedUsers: number;
  usedStorageGb: number;
  usedApiCalls: number;
}

export interface SaasUsageVO {
  tenantId: string;
  usedUsers: number;
  usedStorageGb: number;
  usedApiCalls: number;
  lastReportTime: string;
}

export interface SaasQuotaStatusVO {
  tenantId: string;
  planCode: string;
  maxUsers: number;
  usedUsers: number;
  isUsersExceeded: boolean;
  maxStorageGb: number;
  usedStorageGb: number;
  isStorageExceeded: boolean;
  maxApiCalls: number;
  usedApiCalls: number;
  isApiCallsExceeded: boolean;
}

export interface SaasBillingRecordVO {
  id: string;
  tenantId: string;
  planCode: string;
  action: string;
  amount: number;
  currency: string;
  billingPeriod: string;
  creationTime: string;
}
