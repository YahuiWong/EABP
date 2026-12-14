import type { NavigationGuardNext, RouteLocationNormalized } from "vue-router";
import { ROLE_ROOT } from "@/constants";
import NProgress from "@/utils/nprogress";
import { getAccessToken } from "@/utils/auth";
import { hasAnyAuth, hasWildcardAccess } from "@/utils/permission";
import router from "@/router";
import { usePermissionStore, useUserStore } from "@/store";

const ROUTE_LOAD_RETRY_COOLDOWN_MS = 15000;
let lastRouteLoadFailedAt = 0;
let routeLoadFailureHandling = false;

export function setupPermission() {
  // 白名单路由
  const whiteList = ["/login"];

  router.beforeEach(async (to, from, next) => {
    NProgress.start();

    const isLogin = !!getAccessToken(); // 判断是否登录
    if (isLogin) {
      if (to.path === "/login") {
        // 已登录，访问登录页，跳转到首页
        next({ path: "/" });
      } else {
        const permissionStore = usePermissionStore();
        // 判断路由是否加载完成
        if (permissionStore.isRoutesLoaded) {
          if (to.matched.length === 0) {
            // 路由未匹配，跳转到404
            next("/404");
          } else {
            // 动态设置页面标题
            const title = (to.params.title as string) || (to.query.title as string);
            if (title) {
              to.meta.title = title;
            }
            next();
          }
        } else {
          try {
            // 单飞加载并注册动态路由
            await permissionStore.ensureRoutesLoadedOnce();
            next({ ...to, replace: true });
          } catch (error) {
            console.error('[Permission] generateRoutes error:', error);
            lastRouteLoadFailedAt = Date.now();
            // 移除 clearSessionAndCache 调用，避免因路由加载失败而清除用户会话
            // 只重定向到登录页，让用户可以重新登录
            if (!routeLoadFailureHandling) {
              routeLoadFailureHandling = true;
            }
            redirectToLogin(to, next);
            NProgress.done();
          }
        }
      }
    } else {
      // 未登录，判断是否在白名单中
      if (whiteList.includes(to.path)) {
        next();
      } else {
        // 不在白名单，重定向到登录页
        redirectToLogin(to, next);
        NProgress.done();
      }
    }
  });

  // 后置守卫，保证每次路由跳转结束时关闭进度条
  router.afterEach(() => {
    NProgress.done();
  });
}

// 重定向到登录页
function redirectToLogin(to: RouteLocationNormalized, next: NavigationGuardNext) {
  if (Date.now() - lastRouteLoadFailedAt < ROUTE_LOAD_RETRY_COOLDOWN_MS) {
    next(`/login?redirect=${encodeURIComponent(to.fullPath)}`);
    return;
  }
  const params = new URLSearchParams(to.query as Record<string, string>);
  const queryString = params.toString();
  const redirect = queryString ? `${to.path}?${queryString}` : to.path;
  next(`/login?redirect=${encodeURIComponent(redirect)}`);
}

/** 判断是否有权限 */
export function hasAuth(value: string | string[], type: "button" | "role" = "button") {
  const userInfo = useUserStore().userInfo;
  const roles = Array.isArray(userInfo.roles) ? userInfo.roles : [];
  const perms = Array.isArray(userInfo.perms) ? userInfo.perms : [];

  if (type === "role" && roles.includes(ROLE_ROOT)) {
    return true;
  }

  if (type === "button" && hasWildcardAccess(roles, perms)) {
    return true;
  }

  return hasAnyAuth(value, type === "button" ? perms : roles);
}
