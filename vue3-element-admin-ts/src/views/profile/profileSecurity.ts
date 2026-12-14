import type { ExternalBindingResult } from "@/api/auth/types";
import {
  getExternalProviderDisplayName,
  type ExternalProvider,
} from "@/composables/useExternalOauthFlow";
import type { UserProfileVO } from "@/types/api/system/user";

export type ProfileDialogType = "user" | "password" | "mobile" | "email";
export type ExternalBindingsMap = Partial<Record<ExternalProvider, string>>;
export type ProfileSecurityItemKey = "password" | "mobile" | "email" | ExternalProvider;

export type ProfileSecurityItem = {
  key: ProfileSecurityItemKey;
  title: string;
  description: string;
  statusText: string;
  statusTagType: "success" | "info" | "warning";
  primaryActionLabel: string;
  secondaryActionLabel?: string;
};

const SUPPORTED_EXTERNAL_PROVIDERS: ExternalProvider[] = ["wechat", "github"];

function normalizeOptionalText(value: unknown): string {
  if (value == null) {
    return "";
  }
  if (typeof value === "string") {
    return value.trim();
  }
  return String(value).trim();
}

export function resolveProfileDialogTitle(type: ProfileDialogType, profile: UserProfileVO): string {
  switch (type) {
    case "user":
      return "账号资料";
    case "password":
      return "修改密码";
    case "mobile":
      return profile.mobile ? "更换手机号" : "绑定手机号";
    case "email":
      return profile.email ? "更换邮箱" : "绑定邮箱";
  }
}

export function buildExternalBindingsMap(list: ExternalBindingResult[]): ExternalBindingsMap {
  return list.reduce<ExternalBindingsMap>((acc, item) => {
    const providerUserId = normalizeOptionalText(item.providerUserId);
    if (
      SUPPORTED_EXTERNAL_PROVIDERS.includes(item.provider as ExternalProvider) &&
      providerUserId
    ) {
      acc[item.provider as ExternalProvider] = providerUserId;
    }
    return acc;
  }, {});
}

export function buildProfileSecurityItems(
  profile: UserProfileVO,
  externalBindings: ExternalBindingsMap,
): ProfileSecurityItem[] {
  const mobile = normalizeOptionalText(profile.mobile);
  const email = normalizeOptionalText(profile.email);

  return [
    {
      key: "password",
      title: "账户密码",
      description: "定期修改密码有助于保护账户安全",
      statusText: "建议定期更新",
      statusTagType: "warning",
      primaryActionLabel: "修改",
    },
    {
      key: "mobile",
      title: "手机号",
      description: mobile
        ? `当前已绑定手机号：${mobile}`
        : "未绑定手机号，可用于账号找回和安全验证",
      statusText: mobile ? "已绑定" : "未绑定",
      statusTagType: mobile ? "success" : "info",
      primaryActionLabel: mobile ? "更换" : "绑定",
    },
    {
      key: "email",
      title: "邮箱",
      description: email ? `当前已绑定邮箱：${email}` : "未绑定邮箱，可用于接收通知和找回密码",
      statusText: email ? "已绑定" : "未绑定",
      statusTagType: email ? "success" : "info",
      primaryActionLabel: email ? "更换" : "绑定",
    },
    ...SUPPORTED_EXTERNAL_PROVIDERS.map((provider) => {
      const value = normalizeOptionalText(externalBindings[provider]);
      const displayName = getExternalProviderDisplayName(provider);
      return {
        key: provider,
        title: `${displayName}绑定`,
        description: value
          ? `当前已绑定${displayName}账号：${value}`
          : `未绑定${displayName}账号，可用于快捷登录`,
        statusText: value ? "已绑定" : "未绑定",
        statusTagType: value ? ("success" as const) : ("info" as const),
        primaryActionLabel: value ? "更新" : "绑定",
        secondaryActionLabel: value ? "解绑" : undefined,
      };
    }),
  ];
}
