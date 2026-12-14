import { beforeEach, describe, expect, it, vi } from "vitest";
import MenuAPI from "@/api/system/menu.api";
import request from "@/utils/request";
import { MenuTypeEnum } from "@/enums/system/menu.enum";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("menu api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
    mockedRequest.mockResolvedValue([] as never);
  });

  it("getRoutes should use account Vue3 router endpoint", () => {
    MenuAPI.getRoutes();

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/Vue3Router/pure",
      method: "get",
      silentError: true,
    });
  });

  it("getList should map keyword to menuName query param", () => {
    MenuAPI.getList({ keywords: "系统管理" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu/list",
      method: "get",
      params: {
        menuName: "系统管理",
      },
    });
  });

  it("getList should support the clearer name alias for menu query", () => {
    MenuAPI.getList({ name: "菜单管理" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu/list",
      method: "get",
      params: {
        menuName: "菜单管理",
      },
    });
  });

  it("getList should prefer explicit menuName query param", () => {
    MenuAPI.getList({ keywords: "ignored", menuName: "菜单管理" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu/list",
      method: "get",
      params: {
        menuName: "菜单管理",
      },
    });
  });

  it("getList should normalize backend string menuType values", async () => {
    mockedRequest.mockResolvedValueOnce([
      {
        id: "menu-1",
        menuName: "菜单管理",
        menuType: "Menu",
        children: [
          {
            id: "menu-1-1",
            menuName: "菜单查询",
            menuType: "Component",
          },
        ],
      },
    ]);

    const result = await MenuAPI.getList({ menuName: "菜单管理" });

    expect(result[0].menuType).toBe(2);
    expect(result[0].type).toBe(2);
    expect(result[0].name).toBe("菜单管理");
    expect(result[0].children?.[0].menuType).toBe(3);
    expect(result[0].children?.[0].type).toBe(3);
  });

  it("getFormData should normalize backend string menuType values", async () => {
    mockedRequest.mockResolvedValueOnce({
      id: "menu-1",
      menuName: "菜单管理",
      menuType: "Menu",
      routerPath: "/system/menu/index",
    });

    const result = await MenuAPI.getFormData("menu-1");

    expect(result.menuType).toBe(2);
    expect(result.type).toBe(2);
    expect(result.routePath).toBe("/system/menu/index");
    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu/menu-1",
      method: "get",
    });
  });

  it("create should strip params and normalize menuType payload", () => {
    MenuAPI.create({
      name: "菜单管理",
      type: "Menu",
      routePath: "system/menu",
      params: [{ key: "id", value: "1" }],
      query: "{\"id\":\"1\"}",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu",
      method: "post",
      data: {
        menuName: "菜单管理",
        menuType: MenuTypeEnum.MENU,
        routerPath: "system/menu",
        query: "{\"id\":\"1\"}",
      },
    });
  });

  it("update should strip params and normalize menuType payload", () => {
    MenuAPI.update("menu-1", {
      id: "menu-1",
      name: "菜单管理",
      type: "Component",
      params: [{ key: "id", value: "2" }],
      perm: "system:menu:list",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu/menu-1",
      method: "put",
      data: {
        id: "menu-1",
        menuName: "菜单管理",
        menuType: MenuTypeEnum.BUTTON,
        permissionCode: "system:menu:list",
      },
    });
  });

  it("delete should keep stable ids query params", () => {
    MenuAPI.deleteById("menu-1,menu-2");

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/menu",
      method: "delete",
      params: { ids: "menu-1,menu-2" },
    });
  });
});
