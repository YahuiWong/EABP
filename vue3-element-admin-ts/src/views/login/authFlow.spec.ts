import { describe, expect, it } from "vitest";
import {
  applyPendingExternalBinding,
  buildAccountLoginSeedAfterEmailRegister,
  buildPhoneLoginSeedAfterPhoneRegister,
  createPendingExternalBinding,
  parsePhoneNumber,
  resetPendingExternalBinding,
  resolvePostLoginTarget,
} from "./authFlow";

describe("login auth flow helpers", () => {
  it("should parse valid mainland phone number", () => {
    expect(parsePhoneNumber("13800138000")).toBe(13800138000);
  });

  it("should reject invalid phone number", () => {
    expect(() => parsePhoneNumber("123456")).toThrow("手机号格式不正确");
  });

  it("should reset pending external binding state", () => {
    const binding = createPendingExternalBinding();
    applyPendingExternalBinding(binding, {
      provider: "github",
      providerUserId: "gh_1",
      displayName: "Codex",
      pendingBindingTicket: "ticket-1",
    });

    expect(binding).toEqual({
      provider: "github",
      providerUserId: "gh_1",
      displayName: "Codex",
      ticket: "ticket-1",
    });

    resetPendingExternalBinding(binding);

    expect(binding).toEqual({
      provider: "",
      providerUserId: "",
      displayName: "",
      ticket: "",
    });
  });

  it("should prefer email when pre-filling account login after email register", () => {
    expect(
      buildAccountLoginSeedAfterEmailRegister("tester", "tester@example.com", "Pass123!"),
    ).toEqual({
      username: "tester@example.com",
      password: "Pass123!",
      code: "",
    });
  });

  it("should prefill phone password login after phone register", () => {
    expect(buildPhoneLoginSeedAfterPhoneRegister("13800138000", "Pass456!")).toEqual({
      phone: "13800138000",
      password: "Pass456!",
      smsCode: "",
    });
  });

  it("should resolve redirect path and preserve extra query params", () => {
    expect(
      resolvePostLoginTarget({
        redirect: "/system/user/index",
        source: "oauth",
        tab: "security",
      }),
    ).toEqual({
      path: "/system/user/index",
      query: {
        source: "oauth",
        tab: "security",
      },
    });
  });
});
