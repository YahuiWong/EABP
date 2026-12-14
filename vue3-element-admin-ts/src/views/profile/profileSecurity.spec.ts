import { describe, expect, it } from "vitest";
import {
  buildExternalBindingsMap,
  buildProfileSecurityItems,
  resolveProfileDialogTitle,
} from "./profileSecurity";

describe("profileSecurity", () => {
  it("should build supported external bindings map only", () => {
    expect(
      buildExternalBindingsMap([
        { provider: "wechat", providerUserId: "wx_1" },
        { provider: "github", providerUserId: 1024 },
        { provider: "custom", providerUserId: "custom_1" },
      ]),
    ).toEqual({
      wechat: "wx_1",
      github: "1024",
    });
  });

  it("should derive security items for bound and unbound states", () => {
    const items = buildProfileSecurityItems(
      {
        mobile: 13800138000,
        email: "tester@example.com",
      },
      {
        github: "gh_1",
      },
    );

    expect(items).toHaveLength(5);
    expect(items.find((item) => item.key === "mobile")).toMatchObject({
      statusText: "已绑定",
      primaryActionLabel: "更换",
    });
    expect(items.find((item) => item.key === "email")).toMatchObject({
      statusText: "已绑定",
      primaryActionLabel: "更换",
    });
    expect(items.find((item) => item.key === "wechat")).toMatchObject({
      statusText: "未绑定",
      primaryActionLabel: "绑定",
      secondaryActionLabel: undefined,
    });
    expect(items.find((item) => item.key === "github")).toMatchObject({
      statusText: "已绑定",
      primaryActionLabel: "更新",
      secondaryActionLabel: "解绑",
    });
  });

  it("should resolve dialog titles based on current profile state", () => {
    expect(resolveProfileDialogTitle("mobile", { mobile: "" })).toBe("绑定手机号");
    expect(resolveProfileDialogTitle("mobile", { mobile: "13800138000" })).toBe("更换手机号");
    expect(resolveProfileDialogTitle("email", { email: "" })).toBe("绑定邮箱");
    expect(resolveProfileDialogTitle("email", { email: "tester@example.com" })).toBe("更换邮箱");
  });
});
