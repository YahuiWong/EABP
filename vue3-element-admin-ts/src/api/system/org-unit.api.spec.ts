import { beforeEach, describe, expect, it, vi } from "vitest";
import OrgUnitAPI from "@/api/system/org-unit.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("organization unit api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep organization unit request surface aligned with organization unit endpoints", () => {
    OrgUnitAPI.getList({ keywords: "总部" });
    OrgUnitAPI.getOptions();
    OrgUnitAPI.getFormData("org-1");
    OrgUnitAPI.create({
      organizationUnitName: "集团总部",
      organizationUnitCode: "hq",
      state: true,
      parentId: "0",
      orderNum: 1,
    });
    OrgUnitAPI.update("org-1", {
      organizationUnitName: "集团总部",
      organizationUnitCode: "hq",
      state: true,
      parentId: "0",
      orderNum: 1,
    });
    OrgUnitAPI.deleteByIds("org-1,org-2");
    OrgUnitAPI.getMembers("org-1", { skipCount: 0, maxResultCount: 20, keyword: "sampleuser" });
    OrgUnitAPI.assignMembers("org-1", ["user-1", "user-2"]);
    OrgUnitAPI.removeMembers("org-1", ["user-1"]);
    OrgUnitAPI.getRoles("org-1", { skipCount: 0, maxResultCount: 20, keyword: "admin" });
    OrgUnitAPI.assignRoles("org-1", ["role-1", "role-2"]);
    OrgUnitAPI.removeRoles("org-1", ["role-1"]);

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/organization-unit/list",
      method: "get",
      params: { keywords: "总部" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/organization-unit/options",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/organization-unit/org-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/organization-unit",
      method: "post",
      data: {
        organizationUnitName: "集团总部",
        organizationUnitCode: "hq",
        state: true,
        parentId: "0",
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/organization-unit/org-1",
      method: "put",
      data: {
        organizationUnitName: "集团总部",
        organizationUnitCode: "hq",
        state: true,
        parentId: "0",
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/organization-unit",
      method: "delete",
      params: { ids: "org-1,org-2" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(7, {
      url: "/api/app/organization-unit/org-1/members",
      method: "get",
      params: { skipCount: 0, maxResultCount: 20, keyword: "sampleuser" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(8, {
      url: "/api/app/organization-unit/org-1/members:assign",
      method: "post",
      data: { userIds: ["user-1", "user-2"] },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(9, {
      url: "/api/app/organization-unit/org-1/members:remove",
      method: "post",
      data: { userIds: ["user-1"] },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(10, {
      url: "/api/app/organization-unit/org-1/roles",
      method: "get",
      params: { skipCount: 0, maxResultCount: 20, keyword: "admin" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(11, {
      url: "/api/app/organization-unit/org-1/roles:assign",
      method: "post",
      data: { roleIds: ["role-1", "role-2"] },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(12, {
      url: "/api/app/organization-unit/org-1/roles:remove",
      method: "post",
      data: { roleIds: ["role-1"] },
    });
  });
});
