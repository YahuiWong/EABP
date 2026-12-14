import type { RouteRecordRaw } from "vue-router";

import { isExternal } from "@/utils";

export type DashboardShortcut = {
  title: string;
  path: string;
  description: string;
};

const PREFERRED_SHORTCUTS = [
  "/profile",
  "/my-notice",
  "/system/user",
  "/system/role",
  "/system/menu/index",
  "/system/notice",
  "/system/config",
  "/system/tenant",
] as const;

const EXCLUDED_PATHS = new Set([
  "",
  "/",
  "/login",
  "/redirect",
  "/404",
  "/401",
  "/dashboard",
]);

function normalizeRoutePath(parentPath: string, currentPath: string) {
  if (!currentPath) {
    return parentPath;
  }

  if (currentPath.startsWith("/")) {
    return currentPath;
  }

  const normalizedParent = parentPath === "/" ? "" : parentPath.replace(/\/$/, "");
  return `${normalizedParent}/${currentPath}`.replace(/\/+/g, "/");
}

function buildShortcutDescription(path: string) {
  if (path === "/profile") {
    return "查看资料与安全设置";
  }

  if (path === "/my-notice") {
    return "处理个人通知与已读状态";
  }

  if (path.startsWith("/system/")) {
    return "进入后台管理入口";
  }

  return "打开常用工作入口";
}

function collectRoutes(routes: RouteRecordRaw[], parentPath = ""): DashboardShortcut[] {
  const collected: DashboardShortcut[] = [];

  routes.forEach((route) => {
    const currentPath = normalizeRoutePath(parentPath, route.path?.toString() ?? "");
    const title = route.meta?.title?.toString().trim() ?? "";
    const hidden = route.meta?.hidden === true;

    if (
      currentPath &&
      title &&
      !hidden &&
      !EXCLUDED_PATHS.has(currentPath) &&
      !isExternal(currentPath)
    ) {
      collected.push({
        title,
        path: currentPath,
        description: buildShortcutDescription(currentPath),
      });
    }

    const children = Array.isArray(route.children) ? route.children : [];
    if (children.length > 0) {
      collected.push(...collectRoutes(children, currentPath));
    }
  });

  return collected;
}

export function buildDashboardShortcuts(routes: RouteRecordRaw[], limit = 6) {
  const seen = new Set<string>();
  const deduped = collectRoutes(routes).filter((item) => {
    if (seen.has(item.path)) {
      return false;
    }
    seen.add(item.path);
    return true;
  });

  deduped.sort((left, right) => {
    const leftIndex = PREFERRED_SHORTCUTS.indexOf(left.path as (typeof PREFERRED_SHORTCUTS)[number]);
    const rightIndex = PREFERRED_SHORTCUTS.indexOf(
      right.path as (typeof PREFERRED_SHORTCUTS)[number]
    );

    if (leftIndex !== -1 || rightIndex !== -1) {
      if (leftIndex === -1) return 1;
      if (rightIndex === -1) return -1;
      return leftIndex - rightIndex;
    }

    return left.title.localeCompare(right.title, "zh-CN");
  });

  return deduped.slice(0, limit);
}

export function resolveDashboardGreeting(hour: number) {
  if (hour < 6) {
    return "夜深了，先把关键事项收口。";
  }

  if (hour < 12) {
    return "早上好，先处理今天最重要的事项。";
  }

  if (hour < 18) {
    return "下午好，继续推进当前交付。";
  }

  return "晚上好，适合回顾进展和收口问题。";
}

export function resolveRealtimeStatusLabel(readyState: number) {
  switch (readyState) {
    case WebSocket.OPEN:
      return "已连接";
    case WebSocket.CONNECTING:
      return "连接中";
    case WebSocket.CLOSING:
      return "关闭中";
    default:
      return "未连接";
  }
}

export function resolveRealtimeChannelLabel() {
  return "WebSocket 推送";
}

export function resolveNotificationEntryLabel() {
  return "顶栏铃铛 / 工作台 / 我的通知";
}

export function resolveLayoutModeLabel(layout: "left" | "top" | "mix") {
  switch (layout) {
    case "top":
      return "顶部布局";
    case "mix":
      return "混合布局";
    default:
      return "侧边布局";
  }
}
