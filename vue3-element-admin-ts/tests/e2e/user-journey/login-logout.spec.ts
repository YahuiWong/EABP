import { expect, test } from "@playwright/test";
import { logoutThroughUi, loginThroughUi } from "../helpers/user-journey";

test.describe("auth user journey", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test("account password login should reach dashboard and allow logout through ui", async ({ page }) => {
    await loginThroughUi(page);
    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();
    await expect(page.getByTestId("dashboard-shortcuts")).toBeVisible();
    await logoutThroughUi(page);
    await expect(page.getByRole("tab", { name: "账号登录" })).toBeVisible();
  });
});
