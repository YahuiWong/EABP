/**
 * 前端治理常量统一入口。
 *
 * 第一阶段先统一字面量来源，不直接改动既有 storage key，
 * 避免破坏当前登录态、用户偏好和 compose 联调基线。
 */
export const APP_PREFIX = "eabp-admin";

export const ROLE_ROOT = "ROOT";
export const ROLE_ADMIN = "admin";
export const WILDCARD_PERMISSION = "*:*:*";

export const STORAGE_KEYS = {
  ACCESS_TOKEN: "access_token",
  REFRESH_TOKEN: "refresh_token",
  USER_INFO: "userInfo",
  DICT_CACHE: "dict_cache",
  DEVICE: "device",
  SIZE: "size",
  LANGUAGE: "language",
  SIDEBAR_STATUS: "sidebarStatus",
  ACTIVE_TOP_MENU_PATH: "activeTopMenuPath",
  TAGS_VIEW: "tagsView",
  SIDEBAR_LOGO: "sidebarLogo",
  SIDEBAR_COLOR_SCHEME: "sidebarColorScheme",
  LAYOUT: "layout",
  WATERMARK_ENABLED: "watermarkEnabled",
  THEME_COLOR: "themeColor",
  THEME: "theme",
} as const;

export type StorageKey = (typeof STORAGE_KEYS)[keyof typeof STORAGE_KEYS];
