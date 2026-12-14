import { expect, test, type Page } from "@playwright/test";
import { loginThroughUi } from "../helpers/user-journey";
import { waitForPageStable } from "../helpers/app";

test.describe("layout and theme regression", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test("layout modes, mixed menu source, and theme controls stay healthy through pure ui", async ({
    page,
  }) => {
    await loginThroughUi(page);

    await page.goto("/#/system/user");
    await waitForPageStable(page);
    await expect(page.locator(".layout-left")).toBeVisible();

    await openSettingsDrawer(page);
    await chooseLayout(page, "mix");

    await expect(page.locator(".layout-mix")).toBeVisible();
    const mixSideMenu = page.locator(".layout-mix__side");
    await expect(mixSideMenu).toContainText("用户管理");
    await expect(mixSideMenu).toContainText("角色管理");
    await expect(mixSideMenu).not.toContainText(/DashBoard/i);

    await chooseLayout(page, "top");
    await expect(page.locator(".layout-top")).toBeVisible();
    await expect(page.locator(".layout-top .el-menu--horizontal")).toBeVisible();

    await chooseLayout(page, "left");
    await expect(page.locator(".layout-left")).toBeVisible();

    await ensureLightMode(page);
    await chooseSidebarColor(page, "classic-blue");
    await expectHtmlClass(page, "sidebar-color-blue", true);
    await chooseSidebarColor(page, "minimal-white");
    await expectHtmlClass(page, "sidebar-color-blue", false);

    await toggleTheme(page);
    await expectHtmlClass(page, "dark", true);
    await toggleTheme(page);
    await expectHtmlClass(page, "dark", false);
  });
});

async function openSettingsDrawer(page: Page) {
  const trigger = page.locator('[class*="i-svg:setting"]').first();
  await expect(trigger).toBeVisible();
  await trigger.click();
  await expect(page.locator(".el-drawer:visible")).toBeVisible();
}

async function chooseLayout(page: Page, layout: "left" | "top" | "mix") {
  const layoutItem = page.locator(`.el-drawer:visible .layout-select .layout-item.${layout}`).first();
  await expect(layoutItem).toBeVisible();
  await layoutItem.click();
  await waitForPageStable(page);
}

async function toggleTheme(page: Page) {
  const themeSwitch = page.locator(".el-drawer:visible .el-switch").first();
  await expect(themeSwitch).toBeVisible();
  await themeSwitch.click();
  await waitForPageStable(page);
}

async function ensureLightMode(page: Page) {
  if (await hasHtmlClass(page, "dark")) {
    await toggleTheme(page);
  }

  await expectHtmlClass(page, "dark", false);
}

async function chooseSidebarColor(page: Page, color: "classic-blue" | "minimal-white") {
  const radioText = color === "classic-blue" ? "settings.classicBlue" : "settings.minimalWhite";
  const radio = page
    .locator(".el-drawer:visible .el-radio")
    .filter({ hasText: radioText })
    .first();
  await expect(radio).toBeVisible();
  await radio.click();
  await waitForPageStable(page);
}

async function hasHtmlClass(page: Page, className: string) {
  return page.evaluate((targetClassName) => {
    return document.documentElement.classList.contains(targetClassName);
  }, className);
}

async function expectHtmlClass(page: Page, className: string, expected: boolean) {
  await expect
    .poll(() => hasHtmlClass(page, className), {
      message: `expected html class ${className} to be ${expected ? "present" : "absent"}`,
    })
    .toBe(expected);
}
