import { beforeEach, describe, expect, it, vi } from "vitest";
import PaymentAPI from "@/api/system/payment.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("payment api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call plan and request endpoints", () => {
    PaymentAPI.getPlans();
    PaymentAPI.upsertPlan({
      code: "pro",
      name: "Pro",
      amount: 99,
      currency: "CNY",
      billingCycle: "Monthly",
      isEnabled: true,
      description: "demo",
    });
    PaymentAPI.createRequest({
      planCode: "pro",
      amount: 99,
      provider: "Mock",
    });
    PaymentAPI.markPaid({ paymentRequestId: "req-1", externalTradeNo: "trade-1" });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/payment-management/plans",
      method: "get",
      params: { isEnabled: undefined },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/payment-management/plans/upsert",
      method: "post",
      data: {
        code: "pro",
        name: "Pro",
        amount: 99,
        currency: "CNY",
        billingCycle: "Monthly",
        isEnabled: true,
        description: "demo",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/payment-management/requests",
      method: "post",
      data: {
        planCode: "pro",
        amount: 99,
        provider: "Mock",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/payment-management/requests/mark-paid",
      method: "post",
      data: { paymentRequestId: "req-1", externalTradeNo: "trade-1" },
    });
  });

  it("should call webhook endpoints", () => {
    PaymentAPI.handleWebhook({
      provider: "Mock",
      eventName: "payment.succeeded",
      payload: "{}",
      isSuccess: true,
      orderNo: "PO001",
    });
    PaymentAPI.getWebhookLogs("Mock");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/payment-management/webhooks/handle",
      method: "post",
      data: {
        provider: "Mock",
        eventName: "payment.succeeded",
        payload: "{}",
        isSuccess: true,
        orderNo: "PO001",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/payment-management/webhooks",
      method: "get",
      params: { provider: "Mock" },
    });
  });
});
