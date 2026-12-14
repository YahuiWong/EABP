import axios, { type InternalAxiosRequestConfig, type AxiosResponse } from "axios";
import qs from "qs";
import { useUserStoreHook } from "@/store/modules/user.store";
import { ResultEnum } from "@/enums/api/result.enum";
import { getAccessToken } from "@/utils/auth";
import router from "@/router";

const ROUTE_BOOTSTRAP_API = "/api/app/account/Vue3Router/pure";
const ERROR_NOTIFY_COOLDOWN_MS = 3000;
const errorNotifyCache = new Map<string, number>();

function isSilentErrorRequest(config?: InternalAxiosRequestConfig) {
  if (!config) {
    return false;
  }
  const url = typeof config.url === "string" ? config.url : "";
  return Boolean((config as { silentError?: boolean }).silentError) || url.includes(ROUTE_BOOTSTRAP_API);
}

function notifyError(message: string, key: string) {
  const now = Date.now();
  const last = errorNotifyCache.get(key) ?? 0;
  if (now - last < ERROR_NOTIFY_COOLDOWN_MS) {
    return;
  }
  errorNotifyCache.set(key, now);
  ElMessage.error(message);
}

// 创建 axios 实例
const service = axios.create({
  // API urls in this project are absolute paths like `/api/app/*`,
  // so keep axios baseURL empty to avoid `/api/api/*` duplication.
  baseURL: "",
  timeout: 50000,
  headers: { "Content-Type": "application/json;charset=utf-8" },
  // paramsSerializer: (params) => qs.stringify(params),
  paramsSerializer: (params) => {
    return qs.stringify(params, { indices: false });
  },
});
// 请求拦截器
service.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    if (typeof config.url === "string") {
      config.url = config.url.replace(/^\/api\/api\//, "/api/");
    }

    const accessToken = getAccessToken();
    // 如果 Authorization 设置为 no-auth，则不携带 Token
    if (config.headers.Authorization !== "no-auth" && accessToken) {
      config.headers.Authorization = `Bearer ${accessToken}`;
    } else {
      delete config.headers.Authorization;
    }
    return config;
  },
  (error) => Promise.reject(error),
);
// 响应拦截器
service.interceptors.response.use(
  (response: AxiosResponse) => {
    // 如果响应是二进制流，则直接返回，用于下载文件、Excel 导出等
    if (response.config.responseType === "blob") {
      return response;
    }

    // Some endpoints intentionally return 204 or plain JSON instead of the unified envelope.
    if (response.status === 204 || response.status === 205 || response.data == null || response.data === "") {
      return response.data;
    }

    if (typeof response.data !== "object" || !("code" in response.data)) {
      return response.data;
    }

    const { code, data, msg } = response.data as { code?: number; data?: unknown; msg?: string };
    if (code === ResultEnum.SUCCESS) {
      return data;
    }
    if (code === ResultEnum.ACCESS_TOKEN_INVALID) {
      if (response.config?.url?.includes("/account/refresh")) {
        handleSessionExpired();
        return Promise.reject(new Error(msg || "Refresh token expired"));
      }
      return handleTokenRefresh(response.config as InternalAxiosRequestConfig);
    }
    if (!isSilentErrorRequest(response.config as InternalAxiosRequestConfig)) {
      const errorText = msg || "系统出错";
      notifyError(errorText, `biz:${response.config?.url ?? "unknown"}:${errorText}`);
    }
    return Promise.reject(new Error(msg || "Error"));
  },
  async (error) => {
    console.error("request error", error); // for debug
    const { config, response } = error;
    if (response) {
      const { code, msg } = response.data ?? {};
      if (code === ResultEnum.ACCESS_TOKEN_INVALID) {
        if (config?.url?.includes("/account/refresh")) {
          await handleSessionExpired();
          return Promise.reject(new Error(msg || "Refresh token expired"));
        }
        // Token 过期，刷新 Token
        return handleTokenRefresh(config);
      } else if (code === ResultEnum.REFRESH_TOKEN_INVALID) {
        // 刷新 Token 过期，跳转登录页
        await handleSessionExpired();
        return Promise.reject(new Error(msg || "Error"));
      } else {
        if (!isSilentErrorRequest(config as InternalAxiosRequestConfig)) {
          const errorText = msg || "系统出错";
          notifyError(errorText, `http:${config?.url ?? "unknown"}:${errorText}`);
        }
      }
    }
    return Promise.reject(error);
  },
);
export default service;
// 是否正在刷新标识，避免重复刷新
let isRefreshing = false;
// 因 Token 过期导致的请求等待队列
const waitingQueue: Array<{
  resolve: (value: unknown) => void;
  reject: (reason?: unknown) => void;
  config: InternalAxiosRequestConfig;
}> = [];
// 刷新 Token 处理
async function handleTokenRefresh(config: InternalAxiosRequestConfig) {
  if (!config) {
    return Promise.reject(new Error("request config is required"));
  }

  return new Promise((resolve, reject) => {
    waitingQueue.push({ resolve, reject, config });
    if (!isRefreshing) {
      isRefreshing = true;
      useUserStoreHook()
        .refreshToken()
        .then(() => {
          // 依次重试队列中所有请求，重试后清空队列
          const queue = [...waitingQueue];
          waitingQueue.length = 0;
          queue.forEach((requestItem) => {
            try {
              requestItem.config.headers = requestItem.config.headers ?? {};
              requestItem.config.headers.Authorization = `Bearer ${getAccessToken()}`;
              requestItem.resolve(service(requestItem.config));
            } catch (retryError) {
              requestItem.reject(retryError);
            }
          });
        })
        .catch(async (error) => {
          console.error("handleTokenRefresh error", error);
          const queue = [...waitingQueue];
          waitingQueue.length = 0;
          queue.forEach((requestItem) => requestItem.reject(error));
          // 刷新 Token 失败，跳转登录页
          await handleSessionExpired();
        })
        .finally(() => {
          isRefreshing = false;
        });
    }
  });
}
// 处理会话过期
async function handleSessionExpired() {
  ElNotification({
    title: "提示",
    message: "您的会话已过期，请重新登录",
    type: "info",
  });
  await useUserStoreHook().clearSessionAndCache();
  router.push("/login");
}
