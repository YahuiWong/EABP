import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  createSafeRunId,
  fillField,
  getVisibleDialog,
  loginByApi,
  waitForPageStable,
} from "./helpers/app";

type NotificationItem = {
  id: string;
  title: string;
  content: string;
  isPublished: boolean;
  targetScope: string;
};

const NOTIFICATION_API = "/api/app/notification-management";

test.describe("notification center regression", () => {
  test("admin publish should appear in navbar dropdown and my notice center with read/unread flow", async ({
    page,
    request,
    baseURL,
  }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("notify");

    const existing = await apiGet<NotificationItem[]>(
      request,
      `${rootUrl}${NOTIFICATION_API}?keyword=${encodeURIComponent(unique)}`,
      token,
    );
    for (const item of existing) {
      await apiDelete(request, `${rootUrl}${NOTIFICATION_API}/${item.id}`, token);
    }

    await page.goto("/#/system/notification");
    await waitForPageStable(page);
    await page.getByRole("button", { name: "新增" }).click();
    const dialog = await getVisibleDialog(page);
    await fillField(dialog, "标题", unique);
    await fillField(dialog, "类型", "System");
    await fillField(dialog, "内容", `${unique}-content`);
    await dialog.locator(".el-switch").click();
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }).first(),
    ).toBeVisible();

    const noticeTrigger = page.getByTestId("notice-dropdown-trigger");
    await expect(noticeTrigger).toBeVisible();

    await noticeTrigger.click();
    const dropdownMenu = page.locator(".notice-dropdown__menu:visible").last();
    await expect(dropdownMenu).toContainText(unique);
    await expect(dropdownMenu).toContainText("未读");

    await dropdownMenu
      .locator(".el-dropdown-menu__item")
      .filter({ hasText: unique })
      .first()
      .click();
    const dropdownDetailDialog = await getVisibleDialog(page);
    await expect(dropdownDetailDialog.getByText(`${unique}-content`)).toBeVisible();
    await expect(dropdownDetailDialog.getByText("已读")).toBeVisible();
    await dropdownDetailDialog.locator(".el-dialog__headerbtn").click();

    await noticeTrigger.click();
    await dropdownMenu.getByText("查看全部").click();
    await expect(page).toHaveURL(/#\/my-notice$/);

    await waitForPageStable(page);
    await fillField(page, "通知标题", unique);
    await page.getByRole("button", { name: "搜索" }).click();
    const row = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(row).toBeVisible({ timeout: 15000 });
    await expect(row.getByText("已读")).toBeVisible();

    await row.getByRole("button", { name: "标记未读" }).click();
    await expect(row.getByText("未读")).toBeVisible({ timeout: 15000 });

    await row.getByRole("button", { name: "查看" }).click();
    const detailDialog = await getVisibleDialog(page);
    await expect(detailDialog.getByText(`${unique}-content`)).toBeVisible();
    await expect(detailDialog.getByText("已读")).toBeVisible();
    await detailDialog.locator(".el-dialog__headerbtn").click();

    await expect(row.getByText("已读")).toBeVisible({ timeout: 15000 });
    await row.getByRole("button", { name: "标记未读" }).click();
    await expect(row.getByText("未读")).toBeVisible({ timeout: 15000 });

    const created = await apiGet<NotificationItem[]>(
      request,
      `${rootUrl}${NOTIFICATION_API}?keyword=${encodeURIComponent(unique)}`,
      token,
    );
    for (const item of created) {
      await apiDelete(request, `${rootUrl}${NOTIFICATION_API}/${item.id}`, token);
    }
  });
});
