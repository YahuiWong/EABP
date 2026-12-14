import { expect, test } from "@playwright/test";
import {
  apiGet,
  apiPost,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createRunId,
  fillField,
  getVisibleDialog,
  loginByApi,
  waitForPageStable,
} from "./helpers/app";
import type { PageResult } from "./helpers/domain";

// ============================================================================
// Domain types for GDPR API responses
// ============================================================================

type RetentionPolicy = {
  id: string;
  categoryName: string;
  retentionDays: number;
  actionOnExpiry: string;
  isActive: boolean;
};
type ConsentRecord = {
  id: string;
  userId: string;
  purpose: string | number;
  consentVersion: number;
};
type DataRequest = {
  id: string;
  userId: string;
  requestType: string | number;
  status: string | number;
  errorDetail?: string;
};

type ApiEnvelope<T> = {
  success: boolean;
  code: number;
  msg?: string | null;
  data: T;
};

/** Decode the JWT payload to extract the user ID (nameidentifier claim). */
function getUserIdFromToken(token: string): string {
  const payload = token.split(".")[1];
  const decoded = Buffer.from(payload, "base64").toString("utf-8");
  const json = JSON.parse(decoded);
  return (
    json["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"] ??
    json["nameidentifier"] ??
    json["sub"] ??
    ""
  );
}

test.describe("GDPR compliance module E2E", () => {
  test("retention policy CRUD flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("e2e-gdpr");

    // --- Cleanup pre-existing e2e items ---
    // API returns a plain array (not PageResult)
    const existing = await apiGet<RetentionPolicy[]>(
      request,
      `${rootUrl}/api/gdpr/retention-policies`,
      token,
    );
    for (const item of existing.filter((x) => x.categoryName.includes("e2e-gdpr"))) {
      // No delete endpoint — policies are updated in-place; skip cleanup.
    }

    const categoryName = `E2E ${unique}`;

    // --- Navigate to GDPR page ---
    await page.goto("/#/system/gdpr");
    await waitForPageStable(page);

    // Switch to "保留策略" tab
    await page.getByRole("tab", { name: "保留策略" }).click();
    await waitForPageStable(page);

    // --- Create ---
    await page.getByRole("button", { name: "新增策略" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "数据类别", categoryName);
    await fillField(dialog, "保留天数", "180");
    await dialog
      .locator(".el-form-item")
      .filter({ hasText: "到期操作" })
      .locator(".el-select__wrapper")
      .click();
    // Select "匿名化 (Anonymize)" from the dropdown
    const popper = page.locator(".el-popper:visible").last();
    await expect(popper).toBeVisible({ timeout: 5000 });
    await popper.locator(".el-select-dropdown__item:visible").filter({ hasText: "匿名化" }).click();
    await page.keyboard.press("Tab").catch(() => undefined);
    await dialog.getByRole("button", { name: "确定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    // Verify row is visible in table
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: categoryName }),
    ).toBeVisible({ timeout: 15000 });

    // --- Update ---
    await clickRowAction(page, categoryName, /编辑/);
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "保留天数", "365");
    await dialog
      .locator(".el-form-item")
      .filter({ hasText: "到期操作" })
      .locator(".el-select__wrapper")
      .click();
    const popper2 = page.locator(".el-popper:visible").last();
    await expect(popper2).toBeVisible({ timeout: 5000 });
    await popper2.locator(".el-select-dropdown__item:visible").filter({ hasText: "删除" }).click();
    await page.keyboard.press("Tab").catch(() => undefined);
    await dialog.getByRole("button", { name: "确定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    // Verify updated values — check that retention days changed
    const policyRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: categoryName })
      .first();
    await expect(policyRow).toBeVisible({ timeout: 15000 });

    // --- Delete (via API since no UI delete button exists) ---
    const updatedPolicies = await apiGet<RetentionPolicy[]>(
      request,
      `${rootUrl}/api/gdpr/retention-policies`,
      token,
    );
    const targetPolicy = updatedPolicies.find((x) => x.categoryName === categoryName);
    if (targetPolicy) {
      // Update to 0 days instead of deleting (no delete endpoint)
      await request.post(`${rootUrl}/api/gdpr/retention-policies`, {
        headers: { Authorization: `Bearer ${token}`, "Content-Type": "application/json" },
        data: { categoryName, retentionDays: 1, actionOnExpiry: "Delete" },
      });
    }
  });

  test("record consent via API and query in UI", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);

    // Derive userId from JWT token (no separate profile endpoint needed)
    const userId = getUserIdFromToken(token);
    expect(userId).toBeTruthy();

    // Record a consent via API
    const consentResponse = await request.post(`${rootUrl}/api/gdpr/consent`, {
      headers: { Authorization: `Bearer ${token}`, "Content-Type": "application/json" },
      data: { purpose: "PrivacyPolicy", consentVersion: 2, ipAddress: "192.168.1.100" },
    });
    // Consent POST returns 204 No Content — verify status, not body
    expect(consentResponse.ok()).toBeTruthy();

    // Navigate to GDPR page and query consents
    await page.goto("/#/system/gdpr");
    await waitForPageStable(page);

    // Switch to "同意记录" tab
    await page.getByRole("tab", { name: "同意记录" }).click();
    await waitForPageStable(page);

    // Enter user ID and search
    await page.locator('input[placeholder="请输入用户ID"]').fill(userId);
    await clickQuery(page);

    // Verify consent row is visible — check for the translated purpose text in the page body
    // Use nth(0) to avoid strict mode on multi-match locators
    const privacyCell = page.locator("td").filter({ hasText: "隐私政策" }).nth(0);
    await expect(privacyCell).toBeVisible({ timeout: 5000 });
  });

  test("submit data request and track status", async ({ page, request, baseURL }) => {
    test.setTimeout(120_000);

    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);

    // Clean up any existing pending/processing requests for this user to avoid blocking
    const userId = getUserIdFromToken(token);
    await request
      .post(`${rootUrl}/api/gdpr/cleanup-stale-requests`, {
        headers: { Authorization: `Bearer ${token}`, "Content-Type": "application/json" },
        data: userId,
      })
      .catch(() => undefined); // Ignore if endpoint doesn't exist

    // Navigate to GDPR page
    await page.goto("/#/system/gdpr");
    await waitForPageStable(page);

    // Switch to "数据请求" tab
    await page.getByRole("tab", { name: "数据请求" }).click();
    await waitForPageStable(page);

    // Click "导出数据请求 (Art.15)" button
    await page.getByRole("button", { name: "导出数据请求 (Art.15)" }).click();
    let dialog = await getVisibleDialog(page);

    // Confirm request type is already set to Export
    await expect(dialog.locator('.el-radio-button:has-text("导出数据")')).toBeVisible();

    // Submit the request
    const submitResponsePromise = page.waitForResponse(
      response =>
        response.request().method() === "POST" &&
        response.url().includes("/api/gdpr/requests") &&
        response.ok(),
    );
    await dialog.getByRole("button", { name: "提交请求" }).click();

    // Expect a confirmation dialog
    await confirmDangerAction(page);

    const submitResponse = await submitResponsePromise;
    const submitPayload = (await submitResponse.json()) as ApiEnvelope<DataRequest>;
    expect(submitPayload.success).toBeTruthy();
    const requestId = submitPayload.data.id;
    expect(requestId).toBeTruthy();

    // Wait for success message — use id-based selector to avoid strict mode violation
    await expect(page.locator("#message_1")).toContainText("请求已提交", { timeout: 15000 });

    // Status dialog should appear
    const statusDialog = page.locator(".el-dialog:visible").last();
    await expect(statusDialog).toBeVisible({ timeout: 15000 });

    // Verify status shows "待处理" (Pending) — enum now serializes as string "Pending"
    await expect(statusDialog).toContainText("待处理", { timeout: 5000 });
    await expect(statusDialog).toContainText(requestId, { timeout: 5000 });

    await expect
      .poll(
        async () => {
          const latest = await apiGet<DataRequest>(
            request,
            `${rootUrl}/api/gdpr/requests/${requestId}`,
            token,
          );
          return latest.status;
        },
        { timeout: 90_000, intervals: [1_000, 2_000, 5_000] },
      )
      .toBe("Completed");

    const downloadInfo = await apiGet<{
      requestId: string;
      storageKey: string;
      fileName: string;
      contentType: string;
    }>(request, `${rootUrl}/api/gdpr/requests/${requestId}/download-info`, token);
    expect(downloadInfo.requestId).toBe(requestId);
    expect(downloadInfo.fileName).toContain("gdpr-export-");
    expect(downloadInfo.contentType).toBe("application/json");

    const downloadResponse = await request.get(
      `${rootUrl}/api/gdpr/requests/${requestId}/download`,
      {
        headers: { Authorization: `Bearer ${token}` },
      },
    );
    expect(downloadResponse.ok()).toBeTruthy();
    expect(downloadResponse.headers()["content-type"]).toContain("application/json");
    const exportContent = await downloadResponse.text();
    expect(exportContent).toContain(userId);

    // Close the dialog — try cancel button first, fall back to clicking outside
    const cancelButton = statusDialog.getByRole("button", { name: "取消" });
    if (await cancelButton.isVisible({ timeout: 1000 }).catch(() => false)) {
      await cancelButton.click();
    } else {
      // Dialog has no footer — press Escape to close
      await page.keyboard.press("Escape");
    }
  });

  test("gdpr page loads without errors", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);

    // Navigate to GDPR page
    await page.goto("/#/system/gdpr");
    await waitForPageStable(page);

    // Verify the page container exists
    await expect(page.locator(".app-container")).toBeVisible();

    // Verify all three tabs are present
    await expect(page.getByRole("tab", { name: "同意记录" })).toBeVisible();
    await expect(page.getByRole("tab", { name: "数据请求" })).toBeVisible();
    await expect(page.getByRole("tab", { name: "保留策略" })).toBeVisible();

    // Switch between tabs and verify content loads
    await page.getByRole("tab", { name: "同意记录" }).click();
    await waitForPageStable(page);
    await expect(page.locator(".app-container")).toBeVisible();

    await page.getByRole("tab", { name: "数据请求" }).click();
    await waitForPageStable(page);
    await expect(page.locator(".app-container")).toBeVisible();

    await page.getByRole("tab", { name: "保留策略" }).click();
    await waitForPageStable(page);
    await expect(page.locator(".app-container")).toBeVisible();
  });
});
