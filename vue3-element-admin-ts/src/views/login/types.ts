import type { RegisterData } from "@/api/auth/types";
import type { ExternalProvider } from "@/composables";

export type AuthSceneTab =
  | "login"
  | "phone-login"
  | "external-login"
  | "email-register"
  | "phone-register";

export type PhoneLoginMode = "password" | "code";

export type PendingExternalBinding = {
  provider: ExternalProvider | "";
  providerUserId: string;
  displayName: string;
  ticket: string;
};

export type PhoneLoginFormData = {
  phone: string;
  password: string;
  smsCode: string;
  imageCode: string;
};

export type EmailRegisterFormData = RegisterData & {
  confirmPassword: string;
};

export type PhoneRegisterFormData = RegisterData & {
  confirmPassword: string;
  smsCode: string;
  imageCode: string;
  phoneRaw: string;
};
