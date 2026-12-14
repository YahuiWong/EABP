// src/api/auth/index.ts
import request from '@/utils/request';
import type { AxiosPromise } from 'axios';
import type {
  LoginData,
  LoginResult,
  CaptChaResult,
  EmailCaptchaSendData,
  EmailCaptchaSendResult,
  RegisterData,
  PhoneCaptchaSendData,
  PhoneLoginData,
  ExternalLoginData,
  ExternalBindingCheckResult,
  ExternalBindingData,
  ExternalBindingResult,
  ExternalOauthAuthorizeUrlData,
  ExternalOauthAuthorizeUrlResult,
  ExternalOauthExchangeData,
  ExternalOauthLoginResult,
} from './types';

/**
 * 登录API
 *
 * @param data {LoginData}
 * @returns
 */
export function loginApi(data: LoginData): AxiosPromise<LoginResult> {
  return request({
    url: '/api/app/account/login',
    method: 'post',
    //params: data,
    data:data
  });
}

  /** 刷新 token 接口*/
export function  refreshTokenApi(refreshToken: string) {
    return request<any, LoginResult>({
      url: `/api/app/account/refresh`,
      method: "post",
      params: { refresh_token: refreshToken },
    });
  }
 /** 注销登录接口 */
 export function logoutapi() {
  return request({
    url: `/api/app/account/logout`,
    method: "post",
  });
}
export function getCaptchaApi() {
  return request<any,CaptChaResult>({
    url: '/api/app/account/captcha-image',
    method: 'get',
  });
}

export function sendRegisterEmailCodeApi(data: EmailCaptchaSendData): AxiosPromise<EmailCaptchaSendResult> {
  return request({
    url: "/api/app/account/captcha-email/register",
    method: "post",
    data: {
      email: data.email,
      purpose: data.purpose ?? "register",
    },
  });
}

export function registerApi(data: RegisterData): AxiosPromise<void> {
  return request({
    url: "/api/app/account/register",
    method: "post",
    data,
  });
}

export function sendPhoneRegisterCodeApi(data: PhoneCaptchaSendData): AxiosPromise<{ uuid?: string }> {
  return request({
    url: "/api/app/account/captcha-phone",
    method: "post",
    data,
  });
}

export function sendPhoneLoginCodeApi(data: PhoneCaptchaSendData): AxiosPromise<{ uuid?: string }> {
  return request({
    url: "/api/app/account/captcha-phone/login",
    method: "post",
    data,
  });
}

export function phoneLoginApi(data: PhoneLoginData): AxiosPromise<LoginResult> {
  return request({
    url: "/api/app/account/login/phone",
    method: "post",
    data,
  });
}

export function externalLoginApi(data: ExternalLoginData): AxiosPromise<LoginResult> {
  return request({
    url: "/api/app/account/login/external",
    method: "post",
    data,
  });
}

export function checkExternalBindingApi(
  provider: string,
  providerUserId: string
): AxiosPromise<ExternalBindingCheckResult> {
  return request({
    url: "/api/app/account/external/binding-exists",
    method: "get",
    params: { provider, providerUserId },
  });
}

export function getExternalBindingsApi(): AxiosPromise<ExternalBindingResult[]> {
  return request({
    url: "/api/app/account/external/bindings",
    method: "get",
  });
}

export function bindExternalLoginApi(data: ExternalBindingData): AxiosPromise<ExternalBindingResult> {
  return request({
    url: "/api/app/account/external/bind",
    method: "post",
    data,
  });
}

export function unbindExternalLoginApi(provider: string, providerUserId: string): AxiosPromise<boolean> {
  return request({
    url: "/api/app/account/external/bind",
    method: "delete",
    params: { provider, providerUserId },
  });
}

export function getExternalOauthAuthorizeUrlApi(
  params: ExternalOauthAuthorizeUrlData
): AxiosPromise<ExternalOauthAuthorizeUrlResult> {
  return request({
    url: "/api/app/account/external/oauth/authorize-url",
    method: "get",
    params,
  });
}

export function externalOauthLoginApi(data: ExternalOauthExchangeData): AxiosPromise<ExternalOauthLoginResult> {
  return request({
    url: "/api/app/account/external/oauth/login",
    method: "post",
    data,
  });
}

export function externalOauthBindApi(data: ExternalOauthExchangeData): AxiosPromise<ExternalBindingResult> {
  return request({
    url: "/api/app/account/external/oauth/bind",
    method: "post",
    data,
  });
}
