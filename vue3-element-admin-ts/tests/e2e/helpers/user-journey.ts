import { expect, type Page } from "@playwright/test";
import { confirmDangerAction, waitForPageStable } from "./app";
import { refreshLoginCaptcha } from "./auth";

export async function loginThroughUi(page: Page) {
  const username = process.env.PLAYWRIGHT_LOGIN_EMAIL || "admin@example.com";
  const password = process.env.PLAYWRIGHT_LOGIN_PASSWORD || "123456";

  await page.goto("/#/login");
  await waitForPageStable(page);
  const accountTab = page.getByRole("tab", { name: "账号登录" });
  if (await accountTab.isVisible().catch(() => false)) {
    await accountTab.click();
  }
  await page.locator('input[placeholder="用户名/邮箱"]:visible').fill(username);
  await page.locator('input[placeholder="密码"]:visible').fill(password);
  const captcha = await refreshLoginCaptcha(page);
  await page.locator('input[placeholder="图形验证码"]:visible').fill(captcha.debugCode!);
  await page.getByRole("button", { name: "登录" }).click();
  await expect(page).not.toHaveURL(/#\/login/);
  await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();
}

export async function logoutThroughUi(page: Page) {
  await page.locator(".user-profile").click();
  await page.getByRole("menuitem", { name: /logout/i }).click();
  await confirmDangerAction(page);
  await expect(page).toHaveURL(/#\/login/);
}
