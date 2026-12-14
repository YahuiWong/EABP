import { expect, test } from "@playwright/test";

import { loginThroughUi } from "../helpers/user-journey";

test.describe("dashboard workbench", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test("dashboard should expose workbench cards shortcuts and runtime summary through pure ui", async ({
    page,
  }) => {
    await loginThroughUi(page);

    await expect(page.getByRole("heading", { name: "工作台" })).toBeVisible();
    await expect(page.getByTestId("navbar-runtime-summary")).toContainText(/未读|已连接|连接中|未连接/);
    await expect(page.getByTestId("dashboard-stat-unread")).toContainText("未读通知");
    await expect(page.getByTestId("dashboard-stat-realtime")).toContainText("实时连接");
    await expect(page.getByTestId("dashboard-shortcuts")).toContainText(/个人中心|我的通知|用户管理/);
    await expect(page.getByTestId("dashboard-runtime")).toContainText(/主题模式|菜单布局|路由快照|通知入口|推送通道/);
    await expect(page.getByTestId("dashboard-notifications")).toContainText(/消息通知|查看全部|暂无通知/);
  });
});
