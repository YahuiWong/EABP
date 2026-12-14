import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  refreshTokenApi,
  registerApi,
  sendRegisterEmailCodeApi,
  sendPhoneLoginCodeApi,
  sendPhoneRegisterCodeApi,
  phoneLoginApi,
  externalLoginApi,
  checkExternalBindingApi,
  getExternalOauthAuthorizeUrlApi,
  externalOauthLoginApi,
  externalOauthBindApi,
} from "@/api/auth";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("auth api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("refreshTokenApi should send refresh token in query string", () => {
    refreshTokenApi("refresh-token");

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/refresh",
      method: "post",
      params: { refresh_token: "refresh-token" },
    });
  });

  it("sendRegisterEmailCodeApi should call account captcha email endpoint", () => {
    sendRegisterEmailCodeApi({ email: "test@example.com" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/captcha-email/register",
      method: "post",
      data: {
        email: "test@example.com",
        purpose: "register",
      },
    });
  });

  it("registerApi should post register payload", () => {
    registerApi({
      userName: "tester",
      password: "123456",
      email: "tester@example.com",
      emailCode: "778899",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/register",
      method: "post",
      data: {
        userName: "tester",
        password: "123456",
        email: "tester@example.com",
        emailCode: "778899",
      },
    });
  });

  it("sendPhoneRegisterCodeApi should post phone captcha register payload", () => {
    sendPhoneRegisterCodeApi({ phone: "13800138000", uuid: "u1", code: "c1" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/captcha-phone",
      method: "post",
      data: { phone: "13800138000", uuid: "u1", code: "c1" },
    });
  });

  it("sendPhoneLoginCodeApi should post phone captcha login payload", () => {
    sendPhoneLoginCodeApi({ phone: "13800138000", uuid: "u2", code: "c2" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/captcha-phone/login",
      method: "post",
      data: { phone: "13800138000", uuid: "u2", code: "c2" },
    });
  });

  it("phoneLoginApi should post phone login payload", () => {
    phoneLoginApi({ phone: 13800138000, code: "1111" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/login/phone",
      method: "post",
      data: { phone: 13800138000, code: "1111" },
    });
  });

  it("externalLoginApi should post external login payload", () => {
    externalLoginApi({ provider: "github", providerUserId: "gh_123" });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/login/external",
      method: "post",
      data: { provider: "github", providerUserId: "gh_123" },
    });
  });

  it("checkExternalBindingApi should query binding status", () => {
    checkExternalBindingApi("wechat", "wx_123");

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/external/binding-exists",
      method: "get",
      params: { provider: "wechat", providerUserId: "wx_123" },
    });
  });

  it("getExternalOauthAuthorizeUrlApi should query oauth authorize url", () => {
    getExternalOauthAuthorizeUrlApi({
      provider: "github",
      redirectUri: "http://127.0.0.1:3000/?oauth_provider=github&oauth_scene=login#/login",
      scene: "login",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/external/oauth/authorize-url",
      method: "get",
      params: {
        provider: "github",
        redirectUri: "http://127.0.0.1:3000/?oauth_provider=github&oauth_scene=login#/login",
        scene: "login",
      },
    });
  });

  it("externalOauthLoginApi should post oauth login exchange payload", () => {
    externalOauthLoginApi({
      provider: "github",
      code: "code_1",
      state: "state_1",
      redirectUri: "http://127.0.0.1:3000/?oauth_provider=github&oauth_scene=login#/login",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/external/oauth/login",
      method: "post",
      data: {
        provider: "github",
        code: "code_1",
        state: "state_1",
        redirectUri: "http://127.0.0.1:3000/?oauth_provider=github&oauth_scene=login#/login",
      },
    });
  });

  it("externalOauthBindApi should post oauth bind exchange payload", () => {
    externalOauthBindApi({
      provider: "wechat",
      code: "code_2",
      state: "state_2",
      redirectUri: "http://127.0.0.1:3000/?oauth_provider=wechat&oauth_scene=bind#/profile",
    });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account/external/oauth/bind",
      method: "post",
      data: {
        provider: "wechat",
        code: "code_2",
        state: "state_2",
        redirectUri: "http://127.0.0.1:3000/?oauth_provider=wechat&oauth_scene=bind#/profile",
      },
    });
  });
});
