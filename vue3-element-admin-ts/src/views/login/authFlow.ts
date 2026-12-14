import type { LoginData } from "@/api/auth/types";
import type { ExternalOauthLoginResult } from "@/api/auth/types";
import type { LocationQuery } from "vue-router";
import type { PendingExternalBinding, PhoneLoginFormData } from "./types";

export const PHONE_PATTERN = /^1[3-9]\d{9}$/;

export function parsePhoneNumber(value: string): number {
  if (!PHONE_PATTERN.test(value)) {
    throw new Error("手机号格式不正确");
  }
  return Number(value);
}

export function createPendingExternalBinding(): PendingExternalBinding {
  return {
    provider: "",
    providerUserId: "",
    displayName: "",
    ticket: "",
  };
}

export function resetPendingExternalBinding(binding: PendingExternalBinding): void {
  binding.provider = "";
  binding.providerUserId = "";
  binding.displayName = "";
  binding.ticket = "";
}

export function applyPendingExternalBinding(
  binding: PendingExternalBinding,
  payload: Pick<
    ExternalOauthLoginResult,
    "provider" | "providerUserId" | "displayName" | "pendingBindingTicket"
  >,
): void {
  binding.provider = payload.provider;
  binding.providerUserId = payload.providerUserId || "";
  binding.displayName = payload.displayName || "";
  binding.ticket = payload.pendingBindingTicket || "";
}

export function buildAccountLoginSeedAfterEmailRegister(
  userName: string,
  email: string | undefined,
  password: string,
): Pick<LoginData, "username" | "password" | "code"> {
  return {
    username: email || userName,
    password,
    code: "",
  };
}

export function buildPhoneLoginSeedAfterPhoneRegister(
  phoneRaw: string,
  password: string,
): Pick<PhoneLoginFormData, "phone" | "password" | "smsCode"> {
  return {
    phone: phoneRaw,
    password,
    smsCode: "",
  };
}

export function resolvePostLoginTarget(query: LocationQuery): {
  path: string;
  query: Record<string, unknown>;
} {
  const redirectValue = query.redirect;
  const path = typeof redirectValue === "string" && redirectValue ? redirectValue : "/";
  const nextQuery = Object.entries(query).reduce<Record<string, unknown>>((acc, [key, value]) => {
    if (key !== "redirect") {
      acc[key] = value;
    }
    return acc;
  }, {});

  return {
    path,
    query: nextQuery,
  };
}
