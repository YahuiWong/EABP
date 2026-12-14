// src/router/index.ts
import type { App } from "vue";
import { createRouter, createWebHashHistory, type RouteRecordRaw } from "vue-router";

// export const Layout = () => import('@/layout/index.vue');
export const Layout = () => import("@/layout/index.vue");

// 静态路由
export const constantRoutes: RouteRecordRaw[] = [
  {
    path: "/redirect",
    component: Layout,
    meta: { hidden: true },
    children: [
      {
        path: "/redirect/:path(.*)",
        component: () => import("@/views/redirect/index.vue"),
      },
    ],
  },

  {
    path: "/login",
    component: () => import("@/views/login/index.vue"),
    meta: { hidden: true },
  },

  {
    path: "/",
    component: Layout,
    redirect: "/dashboard",
    children: [
      {
        path: "dashboard",
        component: () => import("@/views/dashboard/index.vue"),
        // 用于 keep-alive 功能，需要与 SFC 中自动推导或显式声明的组件名称一致
        // 参考文档: https://cn.vuejs.org/guide/built-ins/keep-alive.html#include-exclude
        name: "Dashboard",
        meta: {
          title: "dashboard",
          icon: "homepage",
          affix: true,
          keepAlive: true,
        },
      },
      // {
      //   path: '/system',
      //   name: 'system',
      //   meta: { title: 'system', icon: 'Avatar', affix: true },
      //   children: [
      //     {
      //       path: '/userManage',
      //       component: () => import('@/views/system/user.vue'),
      //       name: 'userManage',
      //       meta: { title: 'userManage', icon: 'Avatar', affix: true }
      //     },
      //     {
      //       path: '/userManage1',
      //       component: () => import('@/views/system/user.vue'),
      //       name: 'userManage1',
      //       meta: { title: 'userManage1', icon: 'TakeawayBox', affix: true }
      //     },
      //   ]
      // },
      {
        path: "401",
        component: () => import("@/views/error/401.vue"),
        meta: { hidden: true },
      },
      {
        path: "404",
        component: () => import("@/views/error/404.vue"),
        meta: { hidden: true },
      },
      {
        path: "profile",
        name: "Profile",
        component: () => import("@/views/profile/index.vue"),
        meta: { title: "个人中心", icon: "user", hidden: true },
      },
      {
        path: "my-notice",
        name: "MyNotice",
        component: () => import("@/views/system/notice/MyNotice.vue"),
        meta: { title: "我的通知", icon: "user", hidden: true },
      },
      {
        path: "system/notification",
        name: "NotificationManagement",
        component: () => import("@/views/system/notification/index.vue"),
        meta: { title: "通知管理", icon: "bell", hidden: true },
      },
      // 聊天路由由后端动态菜单配置控制
      // path: "system/chat",
      // name: "Chat",
      // component: () => import("@/views/system/chat/index.vue"),
      // meta: { title: "聊天", icon: "ri-wechat-line", keepAlive: true },
      {
        path: "system/gdpr",
        name: "GDPR",
        component: () => import("@/views/system/gdpr/index.vue"),
        meta: { title: "GDPR合规管理", icon: "lock", hidden: true },
      },
      {
        path: "system/audit-log",
        name: "AuditLogManagement",
        component: () => import("@/views/system/audit-log/index.vue"),
        meta: { title: "审计日志", icon: "tickets", hidden: true },
      },
      {
        path: "monitor/login-logs",
        name: "LoginLog",
        component: () => import("@/views/monitor/logs/login/index.vue"),
        meta: { title: "登录日志", icon: "tickets", hidden: true },
      },
      {
        path: "system/file",
        name: "FileManagement",
        component: () => import("@/views/system/file/index.vue"),
        meta: { title: "文件管理", icon: "folder", hidden: true },
      },
      {
        path: "system/org-unit",
        name: "OrgUnit",
        component: () => import("@/views/system/org-unit/index.vue"),
        meta: { title: "组织单元", icon: "tree", hidden: true },
      },
      {
        path: "system/claim-type",
        name: "ClaimType",
        component: () => import("@/views/system/claim-type/index.vue"),
        meta: { title: "Claim Type", icon: "tickets", hidden: true },
      },
      {
        path: "system/ldap-ad",
        name: "LdapAdManagement",
        component: () => import("@/views/system/ldap-ad/index.vue"),
        meta: { title: "LDAP/AD", icon: "lock", hidden: true },
      },
    ],
  },
];

/**
 * 创建路由
 */
const router = createRouter({
  history: createWebHashHistory(),
  routes: constantRoutes as RouteRecordRaw[],
  // 刷新时，滚动条位置还原
  scrollBehavior: () => ({ left: 0, top: 0 }),
});

/**
 * 重置路由
 */
export function resetRouter() {
  router.replace({ path: "/login" });
  location.reload();
}
// 全局注册 router
export function setupRouter(app: App<Element>) {
  app.use(router);
}

export default router;
