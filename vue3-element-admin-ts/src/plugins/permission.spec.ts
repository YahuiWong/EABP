import { beforeEach, describe, expect, it, vi } from "vitest";

const { useUserStoreMock } = vi.hoisted(() => ({
  useUserStoreMock: vi.fn(),
}));

vi.mock("@/router", () => ({
  default: {
    beforeEach: vi.fn(),
    afterEach: vi.fn(),
    addRoute: vi.fn(),
  },
}));

vi.mock("@/utils/auth", () => ({
  getAccessToken: vi.fn(),
}));

vi.mock("@/utils/nprogress", () => ({
  default: {
    start: vi.fn(),
    done: vi.fn(),
  },
}));

vi.mock("@/store", () => ({
  usePermissionStore: vi.fn(),
  useUserStore: useUserStoreMock,
}));

import { hasAuth } from "@/plugins/permission";

describe("permission hasAuth", () => {
  beforeEach(() => {
    useUserStoreMock.mockReset();
  });

  it("should allow root user for button permission", () => {
    useUserStoreMock.mockReturnValue({
      userInfo: { roles: ["ROOT"], perms: [] },
    });

    expect(hasAuth("system:saas:list", "button")).toBe(true);
  });

  it("should validate normal button permission from perms", () => {
    useUserStoreMock.mockReturnValue({
      userInfo: { roles: ["admin"], perms: ["system:setting:list"] },
    });

    expect(hasAuth("system:setting:list", "button")).toBe(true);
    expect(hasAuth("system:setting:edit", "button")).toBe(false);
  });

  it("should allow wildcard permission for admin", () => {
    useUserStoreMock.mockReturnValue({
      userInfo: { roles: ["admin"], perms: ["*:*:*"] },
    });

    expect(hasAuth("sys:user:add", "button")).toBe(true);
  });

  it("should validate role permission from roles", () => {
    useUserStoreMock.mockReturnValue({
      userInfo: { roles: ["admin", "auditor"], perms: [] },
    });

    expect(hasAuth("admin", "role")).toBe(true);
    expect(hasAuth("guest", "role")).toBe(false);
  });

  it("should support array auth values", () => {
    useUserStoreMock.mockReturnValue({
      userInfo: { roles: ["operator"], perms: ["a", "b"] },
    });

    expect(hasAuth(["x", "b"], "button")).toBe(true);
    expect(hasAuth(["x", "y"], "button")).toBe(false);
  });
});
