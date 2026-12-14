import { beforeEach, describe, expect, it, vi } from "vitest";
import { createPinia, setActivePinia } from "pinia";

const {
  addRouteMock,
  activeTopMenuMock,
  getRoutesMock,
  getUserInfoMock,
  removeRouteMock,
} = vi.hoisted(() => ({
  addRouteMock: vi.fn(),
  activeTopMenuMock: vi.fn(),
  getRoutesMock: vi.fn(),
  getUserInfoMock: vi.fn(),
  removeRouteMock: vi.fn(),
}));

vi.mock("@/router", () => ({
  default: {
    addRoute: addRouteMock,
    removeRoute: removeRouteMock,
  },
  constantRoutes: [
    {
      path: "/login",
      name: "Login",
    },
  ],
}));

vi.mock("@/api/system/menu", () => ({
  default: {
    getRoutes: getRoutesMock,
  },
}));

vi.mock("@/store", () => ({
  store: {} as never,
}));

vi.mock("@/store/modules/user.store", () => ({
  useUserStoreHook: () => ({
    getUserInfo: getUserInfoMock,
  }),
}));

vi.mock("@/store/modules/app.store", () => ({
  useAppStoreHook: () => ({
    activeTopMenu: activeTopMenuMock,
  }),
}));

import { usePermissionStore } from "@/store/modules/permission.store";

describe("permission store", () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    addRouteMock.mockReset();
    activeTopMenuMock.mockReset();
    getRoutesMock.mockReset();
    getUserInfoMock.mockReset();
    removeRouteMock.mockReset();
  });

  it("ensureRoutesLoadedOnce should fetch and register routes only once for concurrent calls", async () => {
    let resolveRoutes: ((value: any[]) => void) | undefined;

    getRoutesMock.mockImplementation(
      () => new Promise<any[]>((resolve) => {
        resolveRoutes = resolve;
      })
    );

    const permissionStore = usePermissionStore();

    const promise1 = permissionStore.ensureRoutesLoadedOnce();
    const promise2 = permissionStore.ensureRoutesLoadedOnce();

    expect(getRoutesMock).toHaveBeenCalledTimes(1);

    resolveRoutes?.([
      {
        path: "/system",
        name: "System",
        component: "Layout",
        children: [
          {
            path: "config",
            name: "SystemConfig",
            component: "system/config/index",
          },
        ],
      },
    ]);

    const [routes1, routes2] = await Promise.all([promise1, promise2]);

    expect(routes1).toHaveLength(1);
    expect(routes2).toHaveLength(1);
    expect(addRouteMock).toHaveBeenCalledTimes(1);
    expect(permissionStore.isRoutesLoaded).toBe(true);
    expect(permissionStore.routes).toHaveLength(2);
  });

  it("reloadPermissionSnapshotOnce should refresh user info and reload routes", async () => {
    getRoutesMock.mockResolvedValue([
      {
        path: "/system",
        name: "System",
        component: "Layout",
      },
    ]);

    const permissionStore = usePermissionStore();

    await permissionStore.reloadPermissionSnapshotOnce();

    expect(getUserInfoMock).toHaveBeenCalledTimes(1);
    expect(getRoutesMock).toHaveBeenCalledTimes(1);
    expect(addRouteMock).toHaveBeenCalledTimes(1);
    expect(permissionStore.isRoutesLoaded).toBe(true);
  });

  it("ensureRoutesLoadedOnce should keep external links in menus but skip router registration", async () => {
    getRoutesMock.mockResolvedValue([
      {
        path: "/system",
        name: "System",
        component: "Layout",
        children: [
          {
            path: "config",
            name: "SystemConfig",
            component: "system/config/index",
          },
          {
            path: "https://docs.example.com",
            name: "DocsLink",
            component: "Layout",
          },
        ],
      },
      {
        path: "https://ccnetcore.com",
        name: "ExternalLink",
        component: "Layout",
      },
      {
        path: "dom_menu_1776700147760",
        name: "DomMenu1776700147760",
        component: "system/menu/index",
      },
    ]);

    const permissionStore = usePermissionStore();

    const routes = await permissionStore.ensureRoutesLoadedOnce();

    expect(routes).toHaveLength(3);
    expect(permissionStore.routes).toHaveLength(4);
    expect(permissionStore.routes[2]?.path).toBe("https://ccnetcore.com");
    expect(permissionStore.routes[3]?.path).toBe("dom_menu_1776700147760");
    expect(addRouteMock).toHaveBeenCalledTimes(2);
    expect(addRouteMock).toHaveBeenCalledWith(
      expect.objectContaining({
        path: "/system",
        children: [
          expect.objectContaining({ path: "config" }),
        ],
      })
    );
    expect(addRouteMock).toHaveBeenCalledWith(
      expect.objectContaining({
        path: "/dom_menu_1776700147760",
      })
    );
  });

  it("syncMixedLayoutMenusByRoute should resolve the top-level menu by activeMenu path", () => {
    const permissionStore = usePermissionStore();

    permissionStore.routes = [
      {
        path: "/",
        name: "Root",
        children: [
          {
            path: "dashboard",
            name: "Dashboard",
          },
        ],
      },
      {
        path: "/system",
        name: "System",
        children: [
          {
            path: "user",
            name: "SystemUser",
          },
          {
            path: "role",
            name: "SystemRole",
          },
        ],
      },
    ];

    permissionStore.syncMixedLayoutMenusByRoute({
      path: "/system/user/detail",
      meta: {
        activeMenu: "/system/user",
      },
    } as never);

    expect(activeTopMenuMock).toHaveBeenCalledWith("/system");
    expect(permissionStore.mixedLayoutLeftRoutes).toHaveLength(2);
    expect(permissionStore.mixedLayoutLeftRoutes[0]?.path).toBe("user");
  });

  it("clearMixedLayoutState should reset side menus and top menu state", () => {
    const permissionStore = usePermissionStore();

    permissionStore.mixedLayoutLeftRoutes = [
      {
        path: "user",
        name: "SystemUser",
      },
    ];

    permissionStore.clearMixedLayoutState();

    expect(permissionStore.mixedLayoutLeftRoutes).toEqual([]);
    expect(activeTopMenuMock).toHaveBeenCalledWith("");
  });
});
