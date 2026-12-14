import { beforeEach, describe, expect, it, vi } from "vitest";
import ClaimTypeAPI from "@/api/system/claim-type.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("claim type api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep stable claim type crud request surface", () => {
    ClaimTypeAPI.getPage({ keyword: "tenant", state: true });
    ClaimTypeAPI.getFormData("claim-1");
    ClaimTypeAPI.create({
      claimType: "tenant_id",
      displayName: "租户编号",
      description: "tenant identity",
      isRequired: true,
      state: true,
      orderNum: 1,
    });
    ClaimTypeAPI.update("claim-1", {
      claimType: "tenant_id",
      displayName: "租户编号",
      description: "tenant identity",
      isRequired: true,
      state: true,
      orderNum: 1,
    });
    ClaimTypeAPI.deleteByIds("claim-1,claim-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/claim-type",
      method: "get",
      params: { keyword: "tenant", state: true },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/claim-type/claim-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/claim-type",
      method: "post",
      data: {
        claimType: "tenant_id",
        displayName: "租户编号",
        description: "tenant identity",
        isRequired: true,
        state: true,
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/claim-type/claim-1",
      method: "put",
      data: {
        claimType: "tenant_id",
        displayName: "租户编号",
        description: "tenant identity",
        isRequired: true,
        state: true,
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/claim-type",
      method: "delete",
      params: { ids: "claim-1,claim-2" },
    });
  });
});
