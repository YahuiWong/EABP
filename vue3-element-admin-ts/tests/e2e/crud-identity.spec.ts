import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  chooseRadio,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  createRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  getVisibleDrawer,
  loginByApi,
  selectFirstOption,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import {
  ClaimTypeItem,
  MenuItem,
  OptionNode,
  PageResult,
  RoleItem,
  UserItem,
  createMobile,
  flattenMenus,
} from "./helpers/domain";

test.describe("identity crud regression", () => {
  test("user crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_user");
    const editedNick = `${unique}_edited`;
    const phone = createMobile(unique);
    const email = `${unique}@example.com`;

    const existing = await apiGet<PageResult<UserItem>>(
      request,
      `${rootUrl}/api/app/user?skipCount=1&maxResultCount=100`,
      token,
    );
    const staleUsers = existing.items.filter(
      (x) =>
        (x.name ?? "").startsWith("e2e_user") ||
        (x.userName ?? "").startsWith("e2e_user") ||
        (x.email ?? "").startsWith("e2e_user") ||
        (x.name ?? "").startsWith("api_probe_user"),
    );
    if (staleUsers.length > 0) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/user?ids=${encodeURIComponent(staleUsers.map((x) => x.id).join(","))}`,
        token,
      );
    }

    const roleOptions = await apiGet<OptionNode[]>(
      request,
      `${rootUrl}/api/app/role/options`,
      token,
    );
    const deptOptions = await apiGet<OptionNode[]>(
      request,
      `${rootUrl}/api/app/dept/options`,
      token,
    );
    const roleLabel = roleOptions[0]?.label;
    expect(roleLabel).toBeTruthy();

    await page.goto("/#/system/user");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_user");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let drawer = await getVisibleDrawer(page);
    await fillField(drawer, "用户名", unique);
    await fillField(drawer, "登录名", unique);
    await fillField(drawer, "用户昵称", unique);
    await selectFirstOption(page, drawer, "所属部门");
    await selectOption(page, drawer, "角色", roleLabel!);
    await fillField(drawer, "手机号码", phone);
    await fillField(drawer, "邮箱", email);
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 20000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    drawer = await getVisibleDrawer(page);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "登录名" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(drawer, "用户昵称", editedNick);
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 20000 });
    await clickQuery(page);
    const userRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(userRow).toContainText(editedNick);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

  test("role crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_role");
    const editedName = `${unique}_edited`;

    const existing = await apiGet<PageResult<RoleItem>>(
      request,
      `${rootUrl}/api/app/role?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existing.items.filter(
      (x) =>
        (x.roleName ?? "").startsWith("e2e_role") ||
        (x.roleName ?? "").startsWith("api_probe_role"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/role?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await page.goto("/#/system/role");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_role");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "角色名称", unique);
    await fillField(dialog, "角色编码", unique);
    await fillField(dialog, "备注", "crud-create");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "角色编码" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "角色名称", editedName);
    await fillField(dialog, "备注", "crud-updated");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });
  test("menu crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_menu");
    const editedName = `${unique}_edited`;
    const routeName = `E2eMenu${Date.now()}`;
    const routePath = unique.toLowerCase();

    const existing = await apiGet<MenuItem[]>(request, `${rootUrl}/api/app/menu/list`, token);
    for (const item of flattenMenus(existing).filter(
      (x) =>
        (x.menuName ?? "").startsWith("e2e_menu") ||
        (x.menuName ?? "").startsWith("api_probe_menu"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/menu?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    const allMenus = flattenMenus(existing);
    const systemMenu =
      allMenus.find((item) => item.menuName === "菜单管理" && item.id) ??
      allMenus.find((item) => item.menuName?.includes("菜单") && item.id && item.routerPath && item.component) ??
      allMenus.find((item) => item.id && item.routerPath && item.component);
    expect(systemMenu?.id).toBeTruthy();

    const systemMenuDetail = await apiGet<MenuItem>(
      request,
      `${rootUrl}/api/app/menu/${systemMenu!.id}`,
      token,
    );
    expect(systemMenuDetail.menuName).toBeTruthy();
    expect(systemMenuDetail.routerPath).toBeTruthy();

    await page.goto("/#/system/menu/index");
    await waitForPageStable(page);
    await fillField(page, "关键字", systemMenuDetail.menuName!);
    await clickQuery(page);
    await expectRowVisible(page, systemMenuDetail.menuName!);

    await clickRowAction(page, systemMenuDetail.menuName!, "编辑");
    let drawer = await getVisibleDrawer(page);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "菜单名称" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(systemMenuDetail.menuName!);
    const routeNameInput = drawer
      .locator(".el-form-item")
      .filter({ hasText: "路由名称" })
      .locator('input:not([type="hidden"])')
      .last();
    if (systemMenuDetail.routerName && await routeNameInput.count()) {
      await expect(routeNameInput).toHaveValue(systemMenuDetail.routerName);
    }
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "路由路径" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(systemMenuDetail.routerPath!);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: /组件路径|布局路径/ })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(systemMenuDetail.component!);
    await drawer.locator(".el-drawer__close-btn").click();
    await drawer.waitFor({ state: "hidden", timeout: 15000 }).catch(() => undefined);

    await fillField(page, "关键字", "e2e_menu");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    drawer = await getVisibleDrawer(page);
    await fillField(drawer, "菜单名称", unique);
    await fillField(drawer, "路由名称", routeName);
    await fillField(drawer, "路由路径", routePath);
    await fillField(drawer, "组件路径", "system/config/index");
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const createdMenus = flattenMenus(
      await apiGet<MenuItem[]>(request, `${rootUrl}/api/app/menu/list?menuName=${encodeURIComponent(unique)}`, token),
    );
    const createdMenu = createdMenus.find((item) => item.menuName === unique);
    expect(createdMenu?.id).toBeTruthy();

    await clickRowAction(page, unique, "编辑");
    drawer = await getVisibleDrawer(page);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "菜单名称" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "路由名称" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(routeName);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "路由路径" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(routePath);
    await fillField(drawer, "菜单名称", editedName);
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    const updatedMenu = await apiGet<MenuItem>(
      request,
      `${rootUrl}/api/app/menu/${createdMenu!.id}`,
      token,
    );
    expect(updatedMenu.menuName).toBe(editedName);
    expect(updatedMenu.routerName).toBe(routeName);
    expect(updatedMenu.routerPath).toBe(routePath);
    expect(updatedMenu.component).toBe("system/config/index");

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });

  test("claim type semantic shell flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_claim_type");
    const editedName = `${unique}_edited`;

    const existing = await apiGet<PageResult<ClaimTypeItem>>(
      request,
      `${rootUrl}/api/app/claim-type?skipCount=1&maxResultCount=100&keyword=e2e_claim_type`,
      token,
    );
    for (const item of existing.items.filter(
      (x) =>
        (x.claimType ?? "").startsWith("e2e_claim_type") ||
        (x.claimType ?? "").startsWith("api_probe_claim_type"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/claim-type?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await page.goto("/#/system/claim-type");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_claim_type");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "显示名称", unique);
    await fillField(dialog, "声明类型", unique);
    await fillField(dialog, "说明", "crud-create");
    await chooseRadio(dialog, "是否必填", "必填");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "声明类型" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "显示名称", editedName);
    await fillField(dialog, "说明", "crud-updated");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });
});
