import { expect, type APIRequestContext, type Locator, type Page } from "@playwright/test";

import { refreshLoginCaptcha } from "./auth";

type ApiEnvelope<T> = {
  success: boolean;
  code: number;
  msg?: string | null;
  data: T;
};

export type AuthSession = {
  token: string;
  refreshToken: string;
};

type CaptchaEnvelope = {
  uuid: string;
  debugCode?: string | null;
};

async function getLoginCaptcha(
  request: APIRequestContext,
  baseURL: string,
): Promise<CaptchaEnvelope> {
  const response = await request.get(`${baseURL}/api/app/account/captcha-image`);
  expect(response.ok()).toBeTruthy();
  const payload = (await response.json()) as ApiEnvelope<CaptchaEnvelope>;
  expect(payload.success).toBeTruthy();
  expect(payload.data.uuid).toBeTruthy();
  expect(payload.data.debugCode).toBeTruthy();
  return payload.data;
}

export async function loginWithPassword(
  request: APIRequestContext,
  baseURL: string,
  userName: string,
  password: string,
): Promise<AuthSession> {
  const captcha = await getLoginCaptcha(request, baseURL);
  const response = await request.post(`${baseURL}/api/app/account/login`, {
    data: {
      userName,
      password,
      uuid: captcha.uuid,
      code: captcha.debugCode,
    },
  });

  expect(response.ok()).toBeTruthy();
  const payload = (await response.json()) as ApiEnvelope<{ token: string; refreshToken: string }>;
  expect(payload.success).toBeTruthy();

  return {
    token: payload.data.token,
    refreshToken: payload.data.refreshToken,
  };
}

export async function loginByApi(
  request: APIRequestContext,
  baseURL: string,
): Promise<AuthSession> {
  return loginWithPassword(
    request,
    baseURL,
    process.env.PLAYWRIGHT_LOGIN_EMAIL || "admin@example.com",
    process.env.PLAYWRIGHT_LOGIN_PASSWORD || "123456",
  );
}

export async function apiGet<T>(
  request: APIRequestContext,
  url: string,
  token: string,
): Promise<T> {
  const response = await request.get(url, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  expect(response.ok()).toBeTruthy();
  const payload = (await response.json()) as ApiEnvelope<T>;
  expect(payload.success).toBeTruthy();
  return payload.data;
}

export async function apiPost<T>(
  request: APIRequestContext,
  url: string,
  token: string,
  data: unknown,
): Promise<T> {
  const response = await request.post(url, {
    headers: {
      Authorization: `Bearer ${token}`,
      "Content-Type": "application/json",
    },
    data,
  });

  expect(response.ok()).toBeTruthy();
  const bodyText = await response.text();
  if (!bodyText.trim()) {
    return undefined as T;
  }

  const payload = JSON.parse(bodyText) as ApiEnvelope<T>;
  expect(payload.success).toBeTruthy();
  return payload.data;
}

export async function apiPut<T>(
  request: APIRequestContext,
  url: string,
  token: string,
  data: unknown,
): Promise<T> {
  const response = await request.put(url, {
    headers: {
      Authorization: `Bearer ${token}`,
      "Content-Type": "application/json",
    },
    data,
  });

  expect(response.ok()).toBeTruthy();
  const bodyText = await response.text();
  if (!bodyText.trim()) {
    return undefined as T;
  }

  const payload = JSON.parse(bodyText) as ApiEnvelope<T>;
  expect(payload.success).toBeTruthy();
  return payload.data;
}

export async function apiDelete(
  request: APIRequestContext,
  url: string,
  token: string,
): Promise<void> {
  const response = await request.delete(url, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  expect(response.ok()).toBeTruthy();
  const bodyText = await response.text();
  if (!bodyText.trim()) {
    return;
  }

  const payload = JSON.parse(bodyText) as ApiEnvelope<unknown>;
  expect(payload.success).toBeTruthy();
}

export async function waitForPageStable(page: Page) {
  await page.waitForLoadState("domcontentloaded");
  await page.waitForTimeout(500);
  await recoverProtectedPageSession(page);
  const loadingMask = page.locator(".el-loading-mask");
  if ((await loadingMask.count()) > 0) {
    await loadingMask
      .last()
      .waitFor({ state: "hidden", timeout: 15000 })
      .catch(() => undefined);
  }
  await recoverProtectedPageSession(page);
}

async function recoverProtectedPageSession(page: Page) {
  const currentUrl = page.url();
  if (!/#\/login/.test(currentUrl)) {
    return;
  }

  const hasExistingToken = await page.evaluate(() => {
    return !!localStorage.getItem("access_token");
  });
  if (!hasExistingToken) {
    return;
  }

  const username = process.env.PLAYWRIGHT_LOGIN_EMAIL || "admin@example.com";
  const password = process.env.PLAYWRIGHT_LOGIN_PASSWORD || "123456";
  const loginHeading = page.getByRole("heading", { name: "欢迎登录" });
  if (!(await loginHeading.isVisible().catch(() => false))) {
    return;
  }

  const accountTab = page.getByRole("tab", { name: "账号登录" });
  if (await accountTab.isVisible().catch(() => false)) {
    await accountTab.click();
  }

  await page.locator('input[placeholder="用户名/邮箱"]:visible').fill(username);
  await page.locator('input[placeholder="密码"]:visible').fill(password);
  const captcha = await refreshLoginCaptcha(page);
  await page.locator('input[placeholder="图形验证码"]:visible').fill(captcha.debugCode!);
  await page.getByRole("button", { name: "登录" }).click();
  await expect(page).not.toHaveURL(/#\/login/, { timeout: 15000 });
  await page.waitForLoadState("domcontentloaded");
  await page.waitForTimeout(300);
}

export async function clickQuery(page: Page) {
  const button = page.getByRole("button", { name: /查询|搜索/ }).first();
  if (await button.isVisible().catch(() => false)) {
    await button.click();
  }
  await waitForPageStable(page);
}

export async function getVisibleDialog(page: Page) {
  const dialog = page.locator(".el-dialog:visible").last();
  await expect(dialog).toBeVisible();
  return dialog;
}

export async function getVisibleDrawer(page: Page) {
  const drawer = page.locator(".el-drawer:visible").last();
  await expect(drawer).toBeVisible();
  return drawer;
}

export async function getVisiblePanel(page: Page) {
  const panel = page.locator(".el-dialog:visible, .el-drawer:visible").last();
  await expect(panel).toBeVisible();
  return panel;
}

export async function fillField(container: Page | Locator, label: string, value: string) {
  if ("url" in container) {
    await recoverProtectedPageSession(container);
  }
  const item = container.locator(".el-form-item").filter({ hasText: label }).first();
  await expect(item).toBeVisible();

  const textarea = item.locator("textarea").first();
  if ((await textarea.count()) > 0) {
    await textarea.fill(value);
    return;
  }

  const input = item.locator('input:not([type="hidden"])').last();
  await input.fill(value);
}

export async function selectOption(
  page: Page,
  container: Page | Locator,
  label: string,
  optionText: string | RegExp,
) {
  const item = container.locator(".el-form-item").filter({ hasText: label }).first();
  await expect(item).toBeVisible();

  const wrapper = item
    .locator(".el-select, .el-tree-select, .el-select__wrapper, .el-input__wrapper")
    .first();
  await wrapper.click();

  const popper = page.locator(".el-popper:visible").last();
  await expect(popper).toBeVisible();

  const option = popper
    .locator(".el-select-dropdown__item:visible, .el-tree-node__content:visible")
    .filter({ hasText: optionText })
    .first();
  await expect(option).toBeVisible();
  await option.click();
  await page.keyboard.press("Tab").catch(() => undefined);
  await popper.waitFor({ state: "hidden", timeout: 3000 }).catch(() => undefined);
}

export async function selectFirstOption(page: Page, container: Page | Locator, label: string) {
  const item = container.locator(".el-form-item").filter({ hasText: label }).first();
  await expect(item).toBeVisible();

  const wrapper = item
    .locator(".el-select, .el-tree-select, .el-select__wrapper, .el-input__wrapper")
    .first();
  await wrapper.click();

  const popper = page.locator(".el-popper:visible").last();
  await expect(popper).toBeVisible();

  const option = popper
    .locator(".el-select-dropdown__item:visible, .el-tree-node__content:visible")
    .first();
  await expect(option).toBeVisible();
  await option.click();
  await page.keyboard.press("Tab").catch(() => undefined);
  await popper.waitFor({ state: "hidden", timeout: 3000 }).catch(() => undefined);
}

export async function chooseRadio(container: Page | Locator, label: string, optionName: string) {
  const item = container.locator(".el-form-item").filter({ hasText: label }).first();
  await expect(item).toBeVisible();
  await item.locator(".el-radio").filter({ hasText: optionName }).first().click();
}

export async function clickRowAction(page: Page, rowText: string, actionName: RegExp | string) {
  const row = page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: rowText }).first();
  await expect(row).toBeVisible({ timeout: 15000 });
  await row.getByRole("button", { name: actionName }).click();
}

export async function confirmDangerAction(page: Page) {
  const confirm = page
    .locator(".el-message-box:visible")
    .getByRole("button", { name: "确定" })
    .last();
  await expect(confirm).toBeVisible({ timeout: 10000 });
  await confirm.click();
}

export async function expectRowVisible(page: Page, rowText: string) {
  const row = page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: rowText }).first();
  await expect(row).toBeVisible({ timeout: 15000 });
}

export async function expectRowHidden(page: Page, rowText: string) {
  await expect(
    page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: rowText }),
  ).toHaveCount(0, {
    timeout: 15000,
  });
}

export function createRunId(prefix: string) {
  return `${prefix}-${Date.now()}`;
}

export function createSafeRunId(prefix: string) {
  return `${prefix}_${Date.now()}`.replace(/[^a-zA-Z0-9_]/g, "_");
}
