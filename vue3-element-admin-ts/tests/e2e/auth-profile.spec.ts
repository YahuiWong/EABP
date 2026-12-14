import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  createSafeRunId,
  fillField,
  getVisibleDialog,
  loginByApi,
  waitForPageStable,
} from "./helpers/app";
import { createMobile } from "./helpers/domain";
import {
  clearClientAuth,
  refreshLoginCaptcha,
  waitForApiEnvelope,
  type VerificationCodePayload,
} from "./helpers/auth";

type PageResult<T> = {
  totalCount: number;
  items: T[];
};

type SettingGroupItem = {
  id: string;
  groupKey: string;
  groupName: string;
};

function decodeJwtPayload(token: string): Record<string, unknown> {
  const [, payload] = token.split(".");
  if (!payload) {
    throw new Error("Invalid jwt token payload.");
  }

  const normalizedPayload = payload.replace(/-/g, "+").replace(/_/g, "/");
  const padding = normalizedPayload.length % 4;
  const paddedPayload =
    padding === 0 ? normalizedPayload : normalizedPayload.padEnd(normalizedPayload.length + (4 - padding), "=");

  return JSON.parse(Buffer.from(paddedPayload, "base64").toString("utf-8")) as Record<string, unknown>;
}

test.describe("auth and profile regression", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test("email register, account login, profile update, and re-login flow", async ({ page }) => {
    const runId = createSafeRunId("auth_email");
    const email = `${runId}@example.com`;
    const changedEmail = `${runId}_changed@example.com`;
    const password = "Pass123!";
    const changedPassword = "Pass456!";
    const mobile = createMobile(runId);
    const nickname = `${runId}_nick`;

    await page.goto("/#/login");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "邮箱注册" }).click();
    await waitForPageStable(page);

    await page.locator('input[placeholder="用户名"]:visible').fill(runId);
    await page.locator('input[placeholder="邮箱"]:visible').fill(email);

    const emailCodeResponse = await waitForApiEnvelope<VerificationCodePayload>(
      page,
      "/api/app/account/captcha-email/register",
      () => page.getByRole("button", { name: "发送验证码" }).click(),
    );
    expect(emailCodeResponse.data.debugCode).toBeTruthy();

    await page
      .locator('input[placeholder="邮箱验证码"]:visible')
      .fill(emailCodeResponse.data.debugCode!);
    await page.locator('input[placeholder="密码(至少6位)"]:visible').fill(password);
    await page.locator('input[placeholder="确认密码"]:visible').fill(password);
    await page.getByRole("button", { name: "注册" }).click();

    await expect(page.getByRole("tab", { name: "账号登录" })).toHaveAttribute(
      "aria-selected",
      "true",
    );
    await expect(page.locator('input[placeholder="用户名/邮箱"]:visible')).toHaveValue(email);
    await expect(page.locator('input[placeholder="密码"]:visible')).toHaveValue(password);

    const loginCaptcha = await refreshLoginCaptcha(page);
    await page.locator('input[placeholder="图形验证码"]:visible').fill(loginCaptcha.debugCode!);
    await page.getByRole("button", { name: "登录" }).click();

    await expect(page).not.toHaveURL(/#\/login/);
    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();

    await page.goto("/#/profile");
    await waitForPageStable(page);
    await expect(page.getByText("账号信息")).toBeVisible();
    await expect(page.locator(".security-item")).toHaveCount(5);
    await expect(
      page
        .locator(".security-item")
        .filter({ hasText: "微信绑定" })
        .getByRole("button", { name: /绑定|更新/ }),
    ).toBeVisible();
    await expect(
      page
        .locator(".security-item")
        .filter({ hasText: "GitHub" })
        .getByRole("button", { name: /绑定|更新/ }),
    ).toBeVisible();

    await page.locator(".user-name .edit-icon").click();
    const accountDialog = await getVisibleDialog(page);
    await fillField(accountDialog, "昵称", nickname);
    await accountDialog.getByRole("button", { name: "确定" }).click();
    await expect(page.locator(".nickname")).toContainText(nickname);

    await page
      .locator(".security-item")
      .filter({ hasText: "手机号" })
      .getByRole("button", { name: /绑定|更换/ })
      .click();
    const mobileDialog = await getVisibleDialog(page);
    await fillField(mobileDialog, "手机号码", mobile);
    const mobileCodeResponse = await waitForApiEnvelope<VerificationCodePayload>(
      page,
      "/api/app/user/mobile/code",
      () => mobileDialog.getByRole("button", { name: "发送验证码" }).click(),
    );
    expect(mobileCodeResponse.data.debugCode).toBeTruthy();
    await fillField(mobileDialog, "验证码", mobileCodeResponse.data.debugCode!);
    await mobileDialog.getByRole("button", { name: "确定" }).click();
    await expect(mobileDialog).toBeHidden();
    await expect(page.locator(".info-card")).toContainText(mobile);
    const securityCard = page.locator(".security-card");
    await securityCard.scrollIntoViewIfNeeded();
    await expect(securityCard.locator(".security-item").filter({ hasText: "手机号" })).toContainText(
      mobile,
    );
    await expect(
      securityCard
        .locator(".security-item")
        .filter({ hasText: "手机号" })
        .getByRole("button", { name: "更换" }),
    ).toBeVisible();

    await page
      .locator(".security-item")
      .filter({ hasText: "邮箱" })
      .getByRole("button", { name: /绑定|更换/ })
      .click();
    const emailDialog = await getVisibleDialog(page);
    await fillField(emailDialog, "邮箱", changedEmail);
    const profileEmailCodeResponse = await waitForApiEnvelope<VerificationCodePayload>(
      page,
      "/api/app/user/email/code",
      () => emailDialog.getByRole("button", { name: "发送验证码" }).click(),
    );
    expect(profileEmailCodeResponse.data.debugCode).toBeTruthy();
    await fillField(emailDialog, "验证码", profileEmailCodeResponse.data.debugCode!);
    await emailDialog.getByRole("button", { name: "确定" }).click();
    await expect(emailDialog).toBeHidden();
    await expect(page.locator(".info-card")).toContainText(changedEmail);
    await securityCard.scrollIntoViewIfNeeded();
    await expect(securityCard.locator(".security-item").filter({ hasText: "邮箱" })).toContainText(
      changedEmail,
    );
    await expect(
      securityCard
        .locator(".security-item")
        .filter({ hasText: "邮箱" })
        .getByRole("button", { name: "更换" }),
    ).toBeVisible();

    await page
      .locator(".security-item")
      .filter({ hasText: "账户密码" })
      .getByRole("button", { name: "修改" })
      .click();
    const passwordDialog = await getVisibleDialog(page);
    await fillField(passwordDialog, "原密码", password);
    await fillField(passwordDialog, "新密码", changedPassword);
    await fillField(passwordDialog, "确认密码", changedPassword);
    await passwordDialog.getByRole("button", { name: "确定" }).click();

    await clearClientAuth(page);
    await page.goto("/#/login");
    await waitForPageStable(page);

    await page.locator('input[placeholder="用户名/邮箱"]:visible').fill(changedEmail);
    await page.locator('input[placeholder="密码"]:visible').fill(changedPassword);
    const reloginCaptcha = await refreshLoginCaptcha(page);
    await page.locator('input[placeholder="图形验证码"]:visible').fill(reloginCaptcha.debugCode!);
    await page.getByRole("button", { name: "登录" }).click();

    await expect(page).not.toHaveURL(/#\/login/);
    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();
  });

  test("phone register and code login flow", async ({ page }) => {
    const runId = createSafeRunId("auth_phone");
    const phone = createMobile(runId);
    const password = "Phone123!";

    await page.goto("/#/login");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "手机注册" }).click();
    await waitForPageStable(page);

    await page.locator('input[placeholder="用户名"]:visible').fill(runId);
    await page.locator('input[placeholder="手机号"]:visible').fill(phone);

    const registerCaptcha = await refreshLoginCaptcha(page);
    await page.locator('input[placeholder="图形验证码"]:visible').fill(registerCaptcha.debugCode!);
    const registerSmsResponse = await waitForApiEnvelope<VerificationCodePayload>(
      page,
      "/api/app/account/captcha-phone",
      () => page.getByRole("button", { name: "发送验证码" }).click(),
    );
    expect(registerSmsResponse.data.debugCode).toBeTruthy();

    await page
      .locator('input[placeholder="短信验证码"]:visible')
      .fill(registerSmsResponse.data.debugCode!);
    await page.locator('input[placeholder="密码(至少6位)"]:visible').fill(password);
    await page.locator('input[placeholder="确认密码"]:visible').fill(password);
    await page.getByRole("button", { name: "注册" }).click();

    await expect(page.getByRole("tab", { name: "手机登录" })).toHaveAttribute(
      "aria-selected",
      "true",
    );
    await page.locator(".el-radio-button").filter({ hasText: "验证码登录" }).click();

    const loginCaptcha = await refreshLoginCaptcha(page);
    await page.locator('input[placeholder="图形验证码"]:visible').fill(loginCaptcha.debugCode!);
    const loginSmsResponse = await waitForApiEnvelope<VerificationCodePayload>(
      page,
      "/api/app/account/captcha-phone/login",
      () => page.getByRole("button", { name: "发送验证码" }).click(),
    );
    expect(loginSmsResponse.data.debugCode).toBeTruthy();

    await page
      .locator('input[placeholder="短信验证码"]:visible')
      .fill(loginSmsResponse.data.debugCode!);
    await page.getByRole("button", { name: "登录" }).click();

    await expect(page).not.toHaveURL(/#\/login/);
    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();
  });

  test("ldap account login auto-create flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const ldapUserName = "ldapops";

    const groups = await apiGet<SettingGroupItem[]>(
      request,
      `${rootUrl}/api/app/setting-management/tabs`,
      token,
    );
    const group = groups.find((item) => item.groupKey === "directory-auth");
    expect(group?.id).toBeTruthy();

    await apiPost<unknown>(
      request,
      `${rootUrl}/api/app/setting-management/group/${group!.id}/items/batch-set`,
      token,
      {
        scope: 0,
        items: [
          { settingKey: "directory.auth.enabled", settingValue: "true" },
          { settingKey: "directory.auth.provider", settingValue: "ldap" },
          { settingKey: "directory.auth.server", settingValue: "openldap" },
          { settingKey: "directory.auth.port", settingValue: "389" },
          { settingKey: "directory.auth.baseDn", settingValue: "dc=eabp,dc=local" },
          { settingKey: "directory.auth.searchBase", settingValue: "ou=users,dc=eabp,dc=local" },
          { settingKey: "directory.auth.bindDn", settingValue: "cn=admin,dc=eabp,dc=local" },
          { settingKey: "directory.auth.bindPassword", settingValue: "admin" },
          { settingKey: "directory.auth.userFilter", settingValue: "(uid={0})" },
          { settingKey: "directory.auth.domain", settingValue: "eabp.local" },
          { settingKey: "directory.auth.autoCreateUser", settingValue: "true" },
          { settingKey: "directory.auth.defaultRoleCode", settingValue: "default" },
        ],
      },
    );

    const users = await apiGet<PageResult<{ id: string; userName: string }>>(
      request,
      `${rootUrl}/api/app/user?keywords=${encodeURIComponent(ldapUserName)}&skipCount=0&maxResultCount=20`,
      token,
    );
    for (const user of users.items.filter((item) => item.userName === ldapUserName)) {
      await apiDelete(request, `${rootUrl}/api/app/user/${user.id}`, token);
    }

    await page.goto("/#/login");
    await waitForPageStable(page);

    await page.locator('input[placeholder="用户名/邮箱"]:visible').fill(ldapUserName);
    await page.locator('input[placeholder="密码"]:visible').fill("admin");
    const captcha = await refreshLoginCaptcha(page);
    await page.locator('input[placeholder="图形验证码"]:visible').fill(captcha.debugCode!);
    await page.getByRole("button", { name: "登录" }).click();

    await expect(page).not.toHaveURL(/#\/login/);
    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();

    const ldapAccessToken = await page.evaluate(() => localStorage.getItem("access_token"));
    expect(ldapAccessToken).toBeTruthy();
    const ldapUserId = decodeJwtPayload(ldapAccessToken!)[
      "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
    ] as string | undefined;
    expect(ldapUserId).toBeTruthy();

    await expect
      .poll(
        async () => {
          const createdUser = await apiGet<{ userName?: string; username?: string; email?: string }>(
            request,
            `${rootUrl}/api/app/user/${ldapUserId}`,
            token,
          );
          const normalizedUserName = createdUser.userName ?? createdUser.username;
          return normalizedUserName === ldapUserName && createdUser.email === "ldapops@eabp.local";
        },
        { timeout: 15000 },
      )
      .toBeTruthy();
  });
});
