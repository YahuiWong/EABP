import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  chooseRadio,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  loginByApi,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import {
  DeptItem,
  DictDataItem,
  DictTypeItem,
  OrgUnitItem,
  PageResult,
  PostItem,
  flattenDepts,
  flattenOrgUnits,
} from "./helpers/domain";

test.describe("organization crud regression", () => {
  test("organization unit semantic shell flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_org_unit");
    const editedName = `${unique}_edited`;
    const userName = `${unique}_user`;
    const roleName = `${unique}_role`;

    const existing = await apiGet<OrgUnitItem[]>(request, `${rootUrl}/api/app/organization-unit/list`, token);
    for (const item of flattenOrgUnits(existing).filter((x) => (x.organizationUnitName ?? "").startsWith("e2e_org_unit"))) {
      await apiDelete(request, `${rootUrl}/api/app/organization-unit?ids=${encodeURIComponent(item.id!)}`, token);
    }

    const userPage = await apiGet<PageResult<{ id: string; userName?: string; username?: string }>>(
      request,
      `${rootUrl}/api/app/user?skipCount=0&maxResultCount=100&keywords=${encodeURIComponent(userName)}`,
      token,
    );
    for (const item of userPage.items.filter((x) => (x.userName ?? x.username ?? "").startsWith(userName))) {
      await apiDelete(request, `${rootUrl}/api/app/user?ids=${encodeURIComponent(item.id)}`, token);
    }

    const rolePage = await apiGet<PageResult<{ id: string; roleName?: string; roleCode?: string }>>(
      request,
      `${rootUrl}/api/app/role?skipCount=0&maxResultCount=100&keywords=${encodeURIComponent(roleName)}`,
      token,
    );
    for (const item of rolePage.items.filter((x) => (x.roleName ?? x.roleCode ?? "").startsWith(roleName))) {
      await apiDelete(request, `${rootUrl}/api/app/role?ids=${encodeURIComponent(item.id)}`, token);
    }

    await apiPost(
      request,
      `${rootUrl}/api/app/user`,
      token,
      {
        userName,
        name: userName,
        nick: userName,
        password: "123456",
        state: true,
        roleIds: [],
        postIds: [],
      },
    );
    await apiPost(
      request,
      `${rootUrl}/api/app/role`,
      token,
      {
        roleName,
        roleCode: roleName,
        state: true,
        orderNum: 1,
        dataScope: 0,
        deptIds: [],
        menuIds: [],
      },
    );

    await page.goto("/#/system/org-unit");
    await waitForPageStable(page);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).first().click();
    let dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "上级单元", "顶级组织单元");
    await fillField(dialog, "单元名称", unique);
    await fillField(dialog, "单元编码", unique);
    await fillField(dialog, "显示排序", "1");
    await chooseRadio(dialog, "单元状态", "正常");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "单元编码" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "单元名称", editedName);
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "成员");
    const drawer = page.locator(".el-drawer:visible").last();
    await expect(drawer).toBeVisible();
    const assignInput = drawer.getByRole("combobox").first();
    await assignInput.click();
    await page.keyboard.type(userName);
    await page.getByRole("option", { name: new RegExp(userName) }).first().click();
    await drawer.getByRole("button", { name: "加入成员" }).click();
    const memberRow = drawer.locator(".el-table__body-wrapper tbody tr").filter({ hasText: userName }).first();
    await expect(memberRow).toBeVisible({
      timeout: 15000,
    });

    await memberRow.getByRole("button", { name: "移出" }).click();
    await expect(memberRow).toBeHidden({
      timeout: 15000,
    });
    await page.keyboard.press("Escape");

    await clickRowAction(page, editedName, "角色");
    const roleDrawer = page.locator(".el-drawer:visible").last();
    await expect(roleDrawer).toBeVisible();
    const roleAssignInput = roleDrawer.getByRole("combobox").first();
    await roleAssignInput.click();
    await page.keyboard.type(roleName);
    await page.getByRole("option", { name: new RegExp(roleName) }).first().click();
    await roleDrawer.getByRole("button", { name: "关联角色" }).click();
    const roleRow = roleDrawer.locator(".el-table__body-wrapper tbody tr").filter({ hasText: roleName }).first();
    await expect(roleRow).toBeVisible({ timeout: 15000 });
    await expect(roleRow).toContainText("自定义数据");

    await roleRow.getByRole("button", { name: "移出" }).click();
    await expect(roleRow).toBeHidden({ timeout: 15000 });
    await page.keyboard.press("Escape");

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);

    const cleanupUsers = await apiGet<PageResult<{ id: string; userName?: string; username?: string }>>(
      request,
      `${rootUrl}/api/app/user?skipCount=0&maxResultCount=100&keywords=${encodeURIComponent(userName)}`,
      token,
    );
    for (const item of cleanupUsers.items.filter((x) => (x.userName ?? x.username ?? "").startsWith(userName))) {
      await apiDelete(request, `${rootUrl}/api/app/user?ids=${encodeURIComponent(item.id)}`, token);
    }
    const cleanupRoles = await apiGet<PageResult<{ id: string; roleName?: string; roleCode?: string }>>(
      request,
      `${rootUrl}/api/app/role?skipCount=0&maxResultCount=100&keywords=${encodeURIComponent(roleName)}`,
      token,
    );
    for (const item of cleanupRoles.items.filter((x) => (x.roleName ?? x.roleCode ?? "").startsWith(roleName))) {
      await apiDelete(request, `${rootUrl}/api/app/role?ids=${encodeURIComponent(item.id)}`, token);
    }
  });

  test("dept crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_dept");
    const editedName = `${unique}_edited`;

    const existing = await apiGet<DeptItem[]>(request, `${rootUrl}/api/app/dept/list`, token);
    for (const item of flattenDepts(existing).filter(
      (x) =>
        (x.deptName ?? "").startsWith("e2e_dept") ||
        (x.deptName ?? "").startsWith("api_probe_dept"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/dept?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await page.goto("/#/system/dept/index");
    await waitForPageStable(page);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).first().click();
    let dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "上级部门", "顶级部门");
    await fillField(dialog, "部门名称", unique);
    await fillField(dialog, "部门编号", unique);
    await fillField(dialog, "显示排序", "1");
    await chooseRadio(dialog, "部门状态", "正常");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "部门编号" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "部门名称", editedName);
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });

  test("post crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_post");
    const editedName = `${unique}_edited`;

    const existing = await apiGet<PageResult<PostItem>>(
      request,
      `${rootUrl}/api/app/post?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existing.items.filter(
      (x) =>
        (x.postName ?? "").startsWith("e2e_post") ||
        (x.postName ?? "").startsWith("api_probe_post"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/post?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await page.goto("/#/system/post/index");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_post");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).first().click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "岗位名称", unique);
    await fillField(dialog, "岗位编码", unique);
    await fillField(dialog, "备注", "crud-create");
    await chooseRadio(dialog, "状态", "正常");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "岗位编码" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "岗位名称", editedName);
    await fillField(dialog, "备注", "crud-updated");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await fillField(page, "关键字", editedName);
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });

  test("dict crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_dict");
    const editedName = `${unique}_edited`;
    const itemLabel = `${unique}_item`;

    const existingTypes = await apiGet<PageResult<DictTypeItem>>(
      request,
      `${rootUrl}/api/app/dictionary-type?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existingTypes.items.filter(
      (x) =>
        (x.dictName ?? "").startsWith("e2e_dict") ||
        (x.dictName ?? "").startsWith("api_probe_dict"),
    )) {
      const dictType = item.dictType!;
      const dictItems = await apiGet<PageResult<DictDataItem>>(
        request,
        `${rootUrl}/api/app/dictionary?skipCount=1&maxResultCount=100&dictType=${encodeURIComponent(dictType)}`,
        token,
      );
      for (const dictItem of dictItems.items) {
        await apiDelete(
          request,
          `${rootUrl}/api/app/dictionary?ids=${encodeURIComponent(dictItem.id!)}`,
          token,
        );
      }
      await apiDelete(
        request,
        `${rootUrl}/api/app/dictionary-type?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    await page.goto("/#/system/dict");
    await waitForPageStable(page);
    await fillField(page, "字典名称", "e2e_dict");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).first().click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "字典名称", unique);
    await fillField(dialog, "字典编码", unique);
    await fillField(dialog, "备注", "crud-create");
    await chooseRadio(dialog, "状态", "启用");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    const dictTypeInput = dialog.getByPlaceholder("请输入字典编码");
    await expect(dictTypeInput).toHaveValue(unique);
    await fillField(dialog, "字典名称", editedName);
    await dictTypeInput.press("Tab").catch(() => undefined);
    await fillField(dialog, "备注", "crud-updated");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    await expect.poll(async () => {
      const updatedTypePage = await apiGet<PageResult<DictTypeItem>>(
        request,
        `${rootUrl}/api/app/dictionary-type?skipCount=1&maxResultCount=100&dictName=${encodeURIComponent(editedName)}`,
        token,
      );
      return updatedTypePage.items.some((x) => x.dictName === editedName);
    }).toBeTruthy();

    await fillField(page, "字典名称", editedName);
    await clickQuery(page);
    await expectRowVisible(page, editedName);

    await clickRowAction(page, editedName, "字典数据");
    await page.waitForURL(/dictitem/, { timeout: 15000 });
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增" }).first().click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "字典项标签", itemLabel);
    await fillField(dialog, "字典项值", itemLabel);
    await fillField(dialog, "备注", "crud-create");
    await chooseRadio(dialog, "状态", "启用");
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, itemLabel);

    const createdDictItemPage = await apiGet<PageResult<DictDataItem>>(
      request,
      `${rootUrl}/api/app/dictionary?skipCount=1&maxResultCount=100&dictType=${encodeURIComponent(unique)}`,
      token,
    );
    const createdDictItemId = createdDictItemPage.items.find((x) => x.dictLabel === itemLabel)?.id;
    expect(createdDictItemId).toBeTruthy();

    await clickRowAction(page, itemLabel, "编辑");
    dialog = await getVisibleDialog(page);
    const dictValueInput = dialog.getByPlaceholder("请输入字典值");
    await expect(dictValueInput).toHaveValue(itemLabel);
    const remarkTextarea = dialog
      .locator(".el-form-item")
      .filter({ hasText: "备注" })
      .locator("textarea")
      .first();
    await expect(remarkTextarea).toHaveValue("crud-create");
    await fillField(dialog, "备注", "crud-updated");
    await remarkTextarea.press("Tab").catch(() => undefined);
    await dialog.getByRole("button", { name: "确 定" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, itemLabel);

    await expect.poll(async () => {
      const updatedDictItemPage = await apiGet<PageResult<DictDataItem>>(
        request,
        `${rootUrl}/api/app/dictionary?skipCount=1&maxResultCount=100&dictType=${encodeURIComponent(unique)}`,
        token,
      );
      const updatedDictItem =
        updatedDictItemPage.items.find((x) => x.id === createdDictItemId) ??
        updatedDictItemPage.items.find((x) => x.dictLabel === itemLabel);
      return updatedDictItem?.remark ?? null;
    }, { timeout: 15000 }).toBe("crud-updated");

    await clickRowAction(page, itemLabel, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, itemLabel);

    await page.goto("/#/system/dict");
    await waitForPageStable(page);
    await fillField(page, "字典名称", editedName);
    await clickQuery(page);
    await clickRowAction(page, editedName, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });
});
