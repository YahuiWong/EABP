import { describe, expect, it } from "vitest";

import {
  buildDashboardShortcuts,
  resolveDashboardGreeting,
  resolveLayoutModeLabel,
  resolveNotificationEntryLabel,
  resolveRealtimeChannelLabel,
  resolveRealtimeStatusLabel,
} from "./workbench";

describe("dashboard workbench helpers", () => {
  it("should build preferred shortcuts from nested route tree", () => {
    const shortcuts = buildDashboardShortcuts([
      {
        path: "/",
        children: [
          {
            path: "dashboard",
            meta: { title: "dashboard" },
          },
          {
            path: "profile",
            meta: { title: "个人中心" },
          },
        ],
      },
      {
        path: "/system",
        meta: { title: "系统管理" },
        children: [
          {
            path: "user",
            meta: { title: "用户管理" },
          },
          {
            path: "role",
            meta: { title: "角色管理" },
          },
        ],
      },
      {
        path: "/my-notice",
        meta: { title: "我的通知" },
      },
    ]);

    expect(shortcuts.map((item) => item.path)).toEqual([
      "/profile",
      "/my-notice",
      "/system/user",
      "/system/role",
      "/system",
    ]);
  });

  it("should resolve greeting by time of day", () => {
    expect(resolveDashboardGreeting(2)).toContain("夜深");
    expect(resolveDashboardGreeting(9)).toContain("早上好");
    expect(resolveDashboardGreeting(15)).toContain("下午好");
    expect(resolveDashboardGreeting(22)).toContain("晚上好");
  });

  it("should resolve layout and realtime labels", () => {
    expect(resolveLayoutModeLabel("left")).toBe("侧边布局");
    expect(resolveLayoutModeLabel("mix")).toBe("混合布局");
    expect(resolveRealtimeStatusLabel(WebSocket.OPEN)).toBe("已连接");
    expect(resolveRealtimeStatusLabel(WebSocket.CONNECTING)).toBe("连接中");
    expect(resolveRealtimeStatusLabel(WebSocket.CLOSED)).toBe("未连接");
    expect(resolveRealtimeChannelLabel()).toContain("WebSocket");
    expect(resolveNotificationEntryLabel()).toContain("顶栏铃铛");
  });
});
