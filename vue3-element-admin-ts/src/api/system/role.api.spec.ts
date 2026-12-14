import { beforeEach, describe, expect, it, vi } from "vitest";
import RoleAPI from "@/api/system/role.api";
import { normalizeRoleDataScope, serializeRoleForm } from "@/types/api/system/role";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("role api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call role permission and data-scope endpoints", () => {
    RoleAPI.getRoleMenuIds("role-1");
    RoleAPI.updateRoleMenus("role-1", ["menu-1", "menu-2"]);
    RoleAPI.updateRoleDataScope({ roleId: "role-1", dataScope: 1, deptIds: ["dept-1"] });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/role/menuids/role-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/role/menus/role-1",
      method: "put",
      data: ["menu-1", "menu-2"],
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/role/data-scope",
      method: "put",
      data: { roleId: "role-1", dataScope: 1, deptIds: ["dept-1"] },
    });
  });

  it("should normalize enum-string data scopes from backend responses", () => {
    expect(normalizeRoleDataScope("ALL")).toBe(0);
    expect(normalizeRoleDataScope("CUSTOM")).toBe(1);
    expect(normalizeRoleDataScope("DEPT")).toBe(2);
    expect(normalizeRoleDataScope("DEPT_FOLLOW")).toBe(3);
    expect(normalizeRoleDataScope("USER")).toBe(4);
    expect(normalizeRoleDataScope(undefined)).toBe(0);
  });

  it("should serialize outgoing role forms to numeric data scope and stable delete params", () => {
    RoleAPI.create({ roleName: "审计", roleCode: "audit", dataScope: "CUSTOM" });
    RoleAPI.update("role-1", { roleName: "审计", roleCode: "audit", dataScope: "DEPT" });
    RoleAPI.deleteByIds("role-1,role-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/role",
      method: "post",
      data: { roleName: "审计", roleCode: "audit", dataScope: 1 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/role/role-1",
      method: "put",
      data: { roleName: "审计", roleCode: "audit", dataScope: 2 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/role",
      method: "delete",
      params: { ids: "role-1,role-2" },
    });
  });

  it("should serialize role form helpers with normalized data scope", () => {
    expect(serializeRoleForm({ roleName: "审计", dataScope: "USER" })).toEqual({
      roleName: "审计",
      dataScope: 4,
    });
  });
});
