import request from "@/utils/request";

const PAYMENT_BASE_URL = "/api/app/payment-management";

const PaymentAPI = {
  getPlans(isEnabled?: boolean) {
    return request<any, PaymentPlanVO[]>({
      url: `${PAYMENT_BASE_URL}/plans`,
      method: "get",
      params: { isEnabled },
    });
  },

  upsertPlan(data: UpsertPaymentPlanForm) {
    return request<any, PaymentPlanVO>({
      url: `${PAYMENT_BASE_URL}/plans/upsert`,
      method: "post",
      data,
    });
  },

  deletePlan(id: string) {
    return request({
      url: `${PAYMENT_BASE_URL}/plans/${id}`,
      method: "delete",
    });
  },

  createRequest(data: CreatePaymentRequestForm) {
    return request<any, PaymentRequestVO>({
      url: `${PAYMENT_BASE_URL}/requests`,
      method: "post",
      data,
    });
  },

  getRequests(query: PaymentRequestQuery = {}) {
    return request<any, PaymentRequestVO[]>({
      url: `${PAYMENT_BASE_URL}/requests`,
      method: "get",
      params: query,
    });
  },

  markPaid(data: ChangePaymentRequestStatusForm) {
    return request<any, PaymentRequestVO>({
      url: `${PAYMENT_BASE_URL}/requests/mark-paid`,
      method: "post",
      data,
    });
  },

  markFailed(data: ChangePaymentRequestStatusForm) {
    return request<any, PaymentRequestVO>({
      url: `${PAYMENT_BASE_URL}/requests/mark-failed`,
      method: "post",
      data,
    });
  },

  cancelRequest(paymentRequestId: string) {
    return request<any, PaymentRequestVO>({
      url: `${PAYMENT_BASE_URL}/requests/${paymentRequestId}/cancel`,
      method: "post",
    });
  },

  handleWebhook(data: HandlePaymentWebhookForm) {
    return request<any, PaymentWebhookLogVO>({
      url: `${PAYMENT_BASE_URL}/webhooks/handle`,
      method: "post",
      data,
    });
  },

  getWebhookLogs(provider?: string) {
    return request<any, PaymentWebhookLogVO[]>({
      url: `${PAYMENT_BASE_URL}/webhooks`,
      method: "get",
      params: { provider },
    });
  },
};

export default PaymentAPI;

export interface PaymentPlanVO {
  id: string;
  code: string;
  name: string;
  amount: number;
  currency: string;
  billingCycle: string;
  isEnabled: boolean;
  description?: string;
  lastModificationTime: string;
}

export interface UpsertPaymentPlanForm {
  id?: string;
  code: string;
  name: string;
  amount: number;
  currency: string;
  billingCycle: string;
  isEnabled: boolean;
  description?: string;
}

export interface PaymentRequestVO {
  id: string;
  orderNo: string;
  tenantId?: string;
  userId?: string;
  planCode: string;
  amount: number;
  currency: string;
  provider: string;
  status: number;
  externalTradeNo?: string;
  failReason?: string;
  paidTime?: string;
  creationTime: string;
  lastModificationTime: string;
}

export interface CreatePaymentRequestForm {
  tenantId?: string;
  userId?: string;
  planCode: string;
  amount?: number;
  currency?: string;
  provider?: string;
}

export interface PaymentRequestQuery {
  tenantId?: string;
  userId?: string;
  status?: number;
  keyword?: string;
}

export interface ChangePaymentRequestStatusForm {
  paymentRequestId: string;
  externalTradeNo?: string;
  reason?: string;
}

export interface HandlePaymentWebhookForm {
  provider: string;
  eventName: string;
  externalTradeNo?: string;
  signature?: string;
  timestamp?: string;
  payload: string;
  orderNo?: string;
  isSuccess: boolean;
  message?: string;
}

export interface PaymentWebhookLogVO {
  id: string;
  provider: string;
  eventName: string;
  externalTradeNo?: string;
  signature?: string;
  timestamp?: string;
  isSignatureValid: boolean;
  payload: string;
  isHandled: boolean;
  resultMessage?: string;
  creationTime: string;
}
