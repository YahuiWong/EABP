import type { RouteLocationNormalizedLoaded, RouteRecordRaw } from "vue-router";
import { constantRoutes } from "@/router";
import { store } from "@/store";
import router from "@/router";
import { useAppStoreHook } from "@/store/modules/app.store";
import { useUserStoreHook } from "@/store/modules/user.store";
import {
  getRegisterableMenuRoutes,
  routeTreeContainsTargetPath,
} from "@/router/menu-route-rules";

import MenuAPI, { type RouteVO } from "@/api/system/menu";
const modules = import.meta.glob("../../views/**/**.vue");
const Layout = () => import("@/layout/index.vue");

export const usePermissionStore = defineStore("permission", () => {
  // 储所有路由，包括静态路由和动态路由
  const routes = ref<RouteRecordRaw[]>([...constantRoutes]);
  // 当前动态路由快照
  const dynamicRoutes = ref<RouteRecordRaw[]>([]);
  // 混合模式左侧菜单路由
  const mixedLayoutLeftRoutes = ref<RouteRecordRaw[]>([]);
  // 路由是否加载完成
  const isRoutesLoaded = ref(false);

  /**
   * 获取后台动态路由数据，解析并注册到全局路由
   *
   * @returns Promise<RouteRecordRaw[]> 解析后的动态路由列表
   */
  async function generateRoutes(): Promise<RouteRecordRaw[]> {
    try {
      const data = await MenuAPI.getRoutes();
      dynamicRoutes.value = parseDynamicRoutes(data);
      routes.value = [...constantRoutes, ...dynamicRoutes.value];
      isRoutesLoaded.value = true;
      return dynamicRoutes.value;
    } catch (error) {
      isRoutesLoaded.value = false;
      throw error;
    }
  }

  /**
   * 根据父菜单路径设置混合模式左侧菜单
   *
   * @param parentPath 父菜单的路径，用于查找对应的菜单项
   */
  const setMixedLayoutLeftRoutes = (parentPath: string) => {
    const matchedItem = routes.value.find((item) => item.path === parentPath);
    mixedLayoutLeftRoutes.value = matchedItem?.children ?? [];
  };

  const clearMixedLayoutState = () => {
    mixedLayoutLeftRoutes.value = [];
    useAppStoreHook().activeTopMenu("");
  };

  const syncMixedLayoutMenusByPath = (targetPath: string) => {
    const matchedTopLevelRoute = routes.value.find((route) =>
      routeTreeContainsTargetPath(route, targetPath)
    );

    const appStore = useAppStoreHook();
    if (!matchedTopLevelRoute) {
      clearMixedLayoutState();
      return;
    }

    appStore.activeTopMenu(matchedTopLevelRoute.path.toString());
    setMixedLayoutLeftRoutes(matchedTopLevelRoute.path.toString());
  };

  const syncMixedLayoutMenusByRoute = (
    routeLike: RouteLocationNormalizedLoaded | RouteRecordRaw
  ) => {
    const activeMenu = routeLike.meta?.activeMenu;
    const targetPath =
      typeof activeMenu === "string" && activeMenu.length > 0 ? activeMenu : routeLike.path.toString();

    syncMixedLayoutMenusByPath(targetPath);
  };

  /**
   * 重置路由
   */
  const resetRouter = () => {
    const constantRouteNames = new Set(constantRoutes.map((route) => route.name).filter(Boolean));

    //  从 router 实例中移除动态路由
    routes.value.forEach((route) => {
      if (route.name && !constantRouteNames.has(route.name)) {
        router.removeRoute(route.name);
      }
    });

    // 清空本地缓存的动态路由和菜单数据
    dynamicRoutes.value = [];
    routes.value = [...constantRoutes];
    mixedLayoutLeftRoutes.value = [];
    isRoutesLoaded.value = false;
  };

  let routeLoadPromise: Promise<RouteRecordRaw[]> | null = null;

  async function loadAndRegisterRoutes(): Promise<RouteRecordRaw[]> {
    const loadedRoutes = await generateRoutes();
    getRegisterableMenuRoutes(loadedRoutes).forEach((route) => {
      router.addRoute(route);
    });
    return loadedRoutes;
  }

  /**
   * 单飞确保动态路由已加载并注册到 vue-router。
   */
  async function ensureRoutesLoadedOnce(): Promise<RouteRecordRaw[]> {
    if (isRoutesLoaded.value) {
      return dynamicRoutes.value;
    }

    if (routeLoadPromise) {
      return routeLoadPromise;
    }

    routeLoadPromise = (async () => {
      try {
        return await loadAndRegisterRoutes();
      } finally {
        routeLoadPromise = null;
      }
    })();

    return routeLoadPromise;
  }

  /**
   * 重新拉取并注册动态路由（单飞）。
   */
  async function reloadDynamicRoutesOnce(): Promise<RouteRecordRaw[]> {
    if (routeLoadPromise) {
      return routeLoadPromise;
    }

    routeLoadPromise = (async () => {
      try {
        resetRouter();
        return await loadAndRegisterRoutes();
      } finally {
        routeLoadPromise = null;
      }
    })();

    return routeLoadPromise;
  }

  let snapshotPromise: Promise<void> | null = null;

  /**
   * 刷新用户权限快照并重新加载路由（单飞）。
   */
  async function reloadPermissionSnapshotOnce(): Promise<void> {
    if (snapshotPromise) {
      return snapshotPromise;
    }

    snapshotPromise = (async () => {
      try {
        await useUserStoreHook().getUserInfo();
        await reloadDynamicRoutesOnce();
      } finally {
        snapshotPromise = null;
      }
    })();

    return snapshotPromise;
  }

  return {
    routes,
    dynamicRoutes,
    mixedLayoutLeftRoutes,
    isRoutesLoaded,
    generateRoutes,
    setMixedLayoutLeftRoutes,
    clearMixedLayoutState,
    syncMixedLayoutMenusByPath,
    syncMixedLayoutMenusByRoute,
    resetRouter,
    ensureRoutesLoadedOnce,
    reloadDynamicRoutesOnce,
    reloadPermissionSnapshotOnce,
  };
});

/**
 * 解析后端返回的路由数据并转换为 Vue Router 兼容的路由配置
 *
 * @param rawRoutes 后端返回的原始路由数据
 * @returns 解析后的路由配置数组
 */
function resolveViewComponent(componentPath: string) {
  const normalizedPath = componentPath.trim().replace(/^\/+/, "").replace(/\.vue$/i, "");

  return (
    modules[`../../views/${normalizedPath}.vue`] ||
    modules[`../../views/${normalizedPath}/index.vue`] ||
    modules["../../views/error/404.vue"]
  );
}

const parseDynamicRoutes = (rawRoutes: RouteVO[]): RouteRecordRaw[] => {
  const parsedRoutes: RouteRecordRaw[] = [];

  rawRoutes.forEach((route) => {
    const normalizedRoute = { ...route } as RouteRecordRaw;

    // 处理组件路径
    normalizedRoute.component =
      normalizedRoute.component?.toString() === "Layout"
        ? Layout
        : resolveViewComponent(normalizedRoute.component?.toString() ?? "");

    // 递归解析子路由
    if (normalizedRoute.children) {
      normalizedRoute.children = parseDynamicRoutes(route.children);
    }

    parsedRoutes.push(normalizedRoute);
  });

  return parsedRoutes;
};
/**
 * 在组件外使用 Pinia store 实例 @see https://pinia.vuejs.org/core-concepts/outside-component-usage.html
 */
export function usePermissionStoreHook() {
  return usePermissionStore(store);
}
