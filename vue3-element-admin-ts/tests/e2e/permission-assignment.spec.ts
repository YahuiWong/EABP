import { expect, test, type Locator, type Page } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  getVisibleDrawer,
  loginByApi,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import {
  MenuItem,
  PageResult,
  RoleItem,
  flattenMenus,
  normalizeRoleDataScope,
} from "./helpers/domain";

async function selectFirstCustomDept(page: Page, dialog: Locator) {
  const item = dialog.locator(".el-form-item").filter({ hasText: "自定义部门" }).first();
  await expect(item).toBeVisible({ timeout: 10000 });

  const trigger = item
    .locator(".el-tree-select, .el-select, .el-select__wrapper, .el-input__wrapper")
    .first();
  await trigger.click();

  const popper = page.locator(".el-popper:visible").last();
  await expect(popper).toBeVisible({ timeout: 10000 });

  const checkbox = popper.locator(".el-checkbox").first();
  await expect(checkbox).toBeVisible({ timeout: 10000 });
  await checkbox.click();

  await expect(item.locator(".el-tag").first()).toBeVisible({ timeout: 10000 });
  await expect(item.getByText("请选择自定义部门")).toHaveCount(0);

  await page.keyboard.press("Escape");
  await popper.waitFor({ state: "hidden", timeout: 3000 }).catch(() => undefined);
}

test.describe("permission assignment regression", () => {
  test("role menu permission assignment and custom data scope flow", async ({
    page,
    request,
    baseURL,
  }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_role_perm");
    const routeName = `E2eRolePerm${Date.now()}`;
    const menuPath = `${unique.toLowerCase()}_menu`;
    const permissionMenuName = `${unique}_menu`;

    const existingRoles = await apiGet<PageResult<RoleItem>>(
      request,
      `${rootUrl}/api/app/role?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existingRoles.items.filter((x) =>
      (x.roleName ?? "").startsWith("e2e_role_perm"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/role?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    const existingMenus = await apiGet<MenuItem[]>(request, `${rootUrl}/api/app/menu/list`, token);
    for (const item of flattenMenus(existingMenus).filter((x) =>
      (x.menuName ?? "").startsWith("e2e_role_perm"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/menu?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await apiPost(request, `${rootUrl}/api/app/menu`, token, {
      menuName: permissionMenuName,
      routerName: routeName,
      routerPath: menuPath,
      component: "system/config/index",
      state: true,
      visible: true,
      keepAlive: true,
    });

    const menuList = await apiGet<MenuItem[]>(request, `${rootUrl}/api/app/menu/list`, token);
    const permissionMenu = flattenMenus(menuList).find((x) => x.menuName === permissionMenuName);
    expect(permissionMenu?.id).toBeTruthy();

    await page.goto("/#/system/role");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_role_perm");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "角色名称", unique);
    await fillField(dialog, "角色编码", unique);
    await fillField(dialog, "备注", "permission-create");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const createdRolePage = await apiGet<PageResult<RoleItem>>(
      request,
      `${rootUrl}/api/app/role?skipCount=1&maxResultCount=100&keywords=${encodeURIComponent(unique)}`,
      token,
    );
    const createdRoleId = createdRolePage.items.find((x) => x.roleName === unique)?.id;
    expect(createdRoleId).toBeTruthy();

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "数据权限", "自定义数据");
    await selectFirstCustomDept(page, dialog);
    await fillField(dialog, "备注", "permission-updated");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const updatedRole = await apiGet<RoleItem>(
      request,
      `${rootUrl}/api/app/role/${createdRoleId}`,
      token,
    );
    expect(normalizeRoleDataScope(updatedRole.dataScope)).toBe(1);
    expect((updatedRole.deptIds ?? []).length).toBeGreaterThan(0);

    await clickRowAction(page, unique, "分配权限");
    const drawer = await getVisibleDrawer(page);
    const filterInput = drawer.getByPlaceholder("菜单权限名称");
    await filterInput.fill(permissionMenuName);
    await page.waitForTimeout(300);
    const treeNode = drawer
      .locator(".el-tree-node")
      .filter({ hasText: permissionMenuName })
      .first();
    await expect(treeNode).toBeVisible({ timeout: 10000 });
    await treeNode.locator(".el-checkbox").first().click();
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 15000 });

    const roleMenuIds = await apiGet<string[]>(
      request,
      `${rootUrl}/api/app/role/menuids/${createdRoleId}`,
      token,
    );
    expect(roleMenuIds).toContain(permissionMenu!.id!);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);

    await apiDelete(
      request,
      `${rootUrl}/api/app/menu?ids=${encodeURIComponent(permissionMenu!.id!)}`,
      token,
    );
  });
});
