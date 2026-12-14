import { expect, type Page, type APIResponse } from '@playwright/test';

export type ApiEnvelope<T> = {
  success: boolean;
  code: number;
  msg?: string | null;
  data: T;
};

export type CaptchaPayload = {
  uuid: string;
  isEnableCaptcha?: boolean;
  debugCode?: string | null;
};

export type VerificationCodePayload = {
  debugCode?: string | null;
  uuid?: string | null;
  expiresInSeconds?: number | null;
};

export async function readApiEnvelope<T>(response: APIResponse | Promise<APIResponse>): Promise<ApiEnvelope<T>> {
  const resolved = await response;
  expect(resolved.ok()).toBeTruthy();
  const payload = (await resolved.json()) as ApiEnvelope<T>;
  expect(payload.success).toBeTruthy();
  return payload;
}

export async function waitForApiEnvelope<T>(
  page: Page,
  urlPart: string,
  action: () => Promise<unknown> | unknown,
  method: 'GET' | 'POST' | 'PUT' | 'DELETE' = 'POST'
): Promise<ApiEnvelope<T>> {
  const responsePromise = page.waitForResponse(
    (response) => response.url().includes(urlPart) && response.request().method() === method,
    { timeout: 20000 }
  );
  await action();
  return readApiEnvelope<T>(responsePromise);
}

export async function refreshLoginCaptcha(page: Page): Promise<CaptchaPayload> {
  const responsePromise = page.waitForResponse(
    (response) =>
      response.url().includes('/api/app/account/captcha-image') && response.request().method() === 'GET',
    { timeout: 20000 }
  );
  const visibleCaptcha = page.locator('.captcha-row img:visible').first();
  await visibleCaptcha.click();
  const payload = await readApiEnvelope<CaptchaPayload>(responsePromise);
  expect(payload.data.uuid).toBeTruthy();
  expect(payload.data.debugCode).toBeTruthy();
  return payload.data;
}

export async function clearClientAuth(page: Page) {
  await page.addInitScript(() => {
    localStorage.removeItem('access_token');
    localStorage.removeItem('refresh_token');
  });
  await page.evaluate(() => {
    localStorage.removeItem('access_token');
    localStorage.removeItem('refresh_token');
  });
}
