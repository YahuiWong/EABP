import { expect, test } from "@playwright/test";
import {
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  waitForPageStable,
} from "../helpers/app";
import { logoutThroughUi, loginThroughUi } from "../helpers/user-journey";

test.describe("cms user journey", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test("account login should support cms page publish lifecycle through pure ui", async ({ page, context }) => {
    const unique = createSafeRunId("journey_cms_page");
    const updatedContent = `${unique}-updated`;

    await loginThroughUi(page);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "页面" }).click();
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增页面" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "标题", unique);
    await fillField(dialog, "Slug", unique);
    await fillField(dialog, "内容", `<p>${unique}</p>`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "发布");
    await waitForPageStable(page);
    await expectRowVisible(page, unique);

    const sitePagePromise = context.waitForEvent("page");
    await clickRowAction(page, unique, "站点");
    const sitePage = await sitePagePromise;
    await sitePage.waitForLoadState("domcontentloaded");
    await expect(sitePage.locator("body")).toContainText(unique);
    await sitePage.close();

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "内容", `<p>${updatedContent}</p>`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const updatedSitePagePromise = context.waitForEvent("page");
    await clickRowAction(page, unique, "站点");
    const updatedSitePage = await updatedSitePagePromise;
    await updatedSitePage.waitForLoadState("domcontentloaded");
    await expect(updatedSitePage.locator("body")).toContainText(updatedContent);
    await updatedSitePage.close();

    await clickRowAction(page, unique, "下线");
    await waitForPageStable(page);
    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);

    await logoutThroughUi(page);
  });
});
