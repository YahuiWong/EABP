// src/store/modules/user.ts
import { defineStore } from "pinia";

import { STORAGE_KEYS } from "@/constants";
import { store } from "@/store";
import { usePermissionStoreHook } from "@/store/modules/permission.store";
import { externalLoginApi, loginApi, logoutapi, phoneLoginApi, refreshTokenApi } from "@/api/auth";
import type { ExternalLoginData, LoginData, LoginResult, PhoneLoginData } from "@/api/auth/types";
import UserAPI, { type UserInfo } from "@/api/system/user.api";
import { setAccessToken, setRefreshToken, getRefreshToken, clearToken } from "@/utils/auth";

const EMPTY_USER_INFO: UserInfo = {
  roles: [],
  perms: [],
};

export const useUserStore = defineStore("user", () => {
  const userInfo = useStorage<UserInfo>(STORAGE_KEYS.USER_INFO, { ...EMPTY_USER_INFO });

  function applyLoginToken(data: LoginResult) {
    const { token, refreshToken } = data;
    setAccessToken(token);
    setRefreshToken(refreshToken);
  }

  /**
/**
 * 登录调用
 *
 * @param {LoginData}
 * @returns
 */
  function login(loginData: LoginData) {
    return new Promise<void>((resolve, reject) => {
      loginApi(loginData)
        .then((data) => {
          applyLoginToken(data);
          resolve();
        })
        .catch((error) => {
          reject(error);
        });
    });
  }

  function loginByPhone(data: PhoneLoginData) {
    return new Promise<void>((resolve, reject) => {
      phoneLoginApi(data)
        .then((result) => {
          applyLoginToken(result);
          resolve();
        })
        .catch((error) => {
          reject(error);
        });
    });
  }

  function loginByExternal(data: ExternalLoginData) {
    return new Promise<void>((resolve, reject) => {
      externalLoginApi(data)
        .then((result) => {
          applyLoginToken(result);
          resolve();
        })
        .catch((error) => {
          reject(error);
        });
    });
  }
  /**
   * 刷新 token
   */
  function refreshToken() {
    const refreshToken = getRefreshToken();
    return new Promise<void>((resolve, reject) => {
      refreshTokenApi(refreshToken)
        .then((data) => {
          const { token, refreshToken } = data;
          setAccessToken(token);
          setRefreshToken(refreshToken);
          resolve();
        })
        .catch((error) => {
          console.log(" refreshToken  刷新失败", error);
          reject(error);
        });
    });
  }
  /**
   * 获取用户信息
   *
   * @returns {UserInfo} 用户信息
   */
  function getUserInfo() {
    return new Promise<UserInfo>((resolve, reject) => {
      UserAPI.getInfo()
        .then((data) => {
          if (!data) {
            reject("Verification failed, please Login again.");
            return;
          }
          Object.assign(userInfo.value, {
            ...EMPTY_USER_INFO,
            ...data,
            roles: Array.isArray(data.roles) ? data.roles : [],
            perms: Array.isArray(data.perms) ? data.perms : [],
          });
          resolve(data);
        })
        .catch((error) => {
          reject(error);
        });
    });
  }
  /**
   * 登出
   */
  function logout() {
    return new Promise<void>((resolve, reject) => {
      logoutapi()
        .then(() => {
          clearSessionAndCache();
          resolve();
        })
        .catch((error) => {
          reject(error);
        });
    });
  }

  /**
   * 清除用户会话和缓存
   */
  function clearSessionAndCache() {
    return new Promise<void>((resolve) => {
      clearToken();
      usePermissionStoreHook().resetRouter();
      // useDictStoreHook().clearDictCache();
      userInfo.value = { ...EMPTY_USER_INFO };
      resolve();
    });
  }

  return {
    userInfo,
    login,
    loginByPhone,
    loginByExternal,
    getUserInfo,
    logout,
    refreshToken,
    clearSessionAndCache,
  };
});

// 非setup
export function useUserStoreHook() {
  return useUserStore(store);
}
