import { expect, test, type Locator, type Page } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  apiPut,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDrawer,
  loginByApi,
  selectFirstOption,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import { OptionNode, PageResult, PostItem, RoleItem, UserItem, createMobile } from "./helpers/domain";

type UserFormDto = {
  id?: string;
  name?: string;
  username?: string;
  nick?: string;
  deptId?: string;
  roleIds?: string[];
  postIds?: string[];
  email?: string;
  phone?: number | string;
};

test.describe("user assignment regression", () => {
  test("user create and edit should persist dept role and post assignments", async ({
    page,
    request,
    baseURL,
  }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_user_assign");
    const email = `${unique}@example.com`;
    const phone = createMobile(unique);

    const staleUsers = await apiGet<PageResult<UserItem>>(
      request,
      `${rootUrl}/api/app/user?skipCount=1&maxResultCount=100`,
      token,
    );
    const staleUserIds = staleUsers.items
      .filter(
        (x) =>
          (x.name ?? "").startsWith("e2e_user_assign") ||
          (x.userName ?? "").startsWith("e2e_user_assign") ||
          (x.email ?? "").startsWith("e2e_user_assign"),
      )
      .map((x) => x.id);
    if (staleUserIds.length > 0) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/user?ids=${encodeURIComponent(staleUserIds.join(","))}`,
        token,
      );
    }

    const staleRoles = await apiGet<PageResult<RoleItem>>(
      request,
      `${rootUrl}/api/app/role?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of staleRoles.items.filter((x) =>
      (x.roleName ?? "").startsWith("e2e_user_assign"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/role?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    const stalePosts = await apiGet<PageResult<PostItem>>(
      request,
      `${rootUrl}/api/app/post?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of stalePosts.items.filter((x) =>
      (x.postName ?? "").startsWith("e2e_user_assign"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/post?ids=${encodeURIComponent(item.id!)}`,
        token,
      );
    }

    const createRole = async (suffix: string) =>
      apiPost<RoleItem>(request, `${rootUrl}/api/app/role`, token, {
        roleName: `${unique}_${suffix}`,
        roleCode: `${unique}_${suffix}`,
        state: true,
        orderNum: 1,
        dataScope: 0,
        deptIds: [],
        menuIds: [],
      });

    const createPostEntity = async (suffix: string) =>
      apiPost<PostItem>(request, `${rootUrl}/api/app/post`, token, {
        postName: `${unique}_${suffix}`,
        postCode: `${unique}_${suffix}`,
        state: true,
        orderNum: 1,
        remark: `post-${suffix}`,
        deptIds: [],
        menuIds: [],
      });

    const roleA = await createRole("role_a");
    const roleB = await createRole("role_b");
    const postA = await createPostEntity("post_a");
    const postB = await createPostEntity("post_b");

    const deptOptions = await apiGet<OptionNode[]>(request, `${rootUrl}/api/app/dept/options`, token);
    expect(deptOptions.length).toBeGreaterThan(0);

    await page.goto("/#/system/user");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_user_assign");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let drawer = await getVisibleDrawer(page);
    await fillField(drawer, "用户名", unique);
    await fillField(drawer, "登录名", unique);
    await fillField(drawer, "用户昵称", unique);
    await selectFirstOption(page, drawer, "所属部门");
    await selectOption(page, drawer, "角色", `${unique}_role_a`);
    await selectOption(page, drawer, "岗位", `${unique}_post_a`);
    await fillField(drawer, "手机号码", phone);
    await fillField(drawer, "邮箱", email);
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 20000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const createdUsers = await apiGet<PageResult<UserItem>>(
      request,
      `${rootUrl}/api/app/user?skipCount=1&maxResultCount=100&keywords=${encodeURIComponent(unique)}`,
      token,
    );
    const createdUserId = createdUsers.items.find(
      (x) => x.name === unique || x.userName === unique || x.email === email,
    )?.id;
    expect(createdUserId).toBeTruthy();

    const createdUser = await apiGet<UserFormDto>(
      request,
      `${rootUrl}/api/app/user/${createdUserId}`,
      token,
    );
    expect(createdUser.deptId).toBeTruthy();
    expect(createdUser.roleIds ?? []).toContain(roleA.id!);
    expect(createdUser.postIds ?? []).toContain(postA.id!);

    await apiPut(
      request,
      `${rootUrl}/api/app/user/${createdUserId}`,
      token,
      {
        ...createdUser,
        roleIds: Array.from(new Set([...(createdUser.roleIds ?? []), roleA.id!, roleB.id!])),
        postIds: Array.from(new Set([...(createdUser.postIds ?? []), postA.id!, postB.id!])),
      },
    );

    await clickRowAction(page, unique, "编辑");
    drawer = await getVisibleDrawer(page);
    const nickInput = drawer
      .locator(".el-form-item")
      .filter({ hasText: "用户昵称" })
      .locator('input:not([type="hidden"])')
      .last();
    await expect(nickInput).toHaveValue(unique);
    await fillField(drawer, "用户昵称", `${unique}_edited`);
    await nickInput.press("Tab").catch(() => undefined);
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 20000 });

    await expect.poll(async () => {
      const polledUser = await apiGet<UserFormDto>(
        request,
        `${rootUrl}/api/app/user/${createdUserId}`,
        token,
      );
      return polledUser.nick ?? null;
    }).toBe(`${unique}_edited`);

    await clickQuery(page);
    await expectRowVisible(page, unique);

    const updatedUser = await apiGet<UserFormDto>(
      request,
      `${rootUrl}/api/app/user/${createdUserId}`,
      token,
    );
    expect(updatedUser.nick).toBe(`${unique}_edited`);
    expect(updatedUser.roleIds ?? []).toEqual(expect.arrayContaining([roleA.id!, roleB.id!]));
    expect(updatedUser.postIds ?? []).toEqual(expect.arrayContaining([postA.id!, postB.id!]));

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);

    await apiDelete(request, `${rootUrl}/api/app/post?ids=${encodeURIComponent(postA.id!)}`, token);
    await apiDelete(request, `${rootUrl}/api/app/post?ids=${encodeURIComponent(postB.id!)}`, token);
    await apiDelete(request, `${rootUrl}/api/app/role?ids=${encodeURIComponent(roleA.id!)}`, token);
    await apiDelete(request, `${rootUrl}/api/app/role?ids=${encodeURIComponent(roleB.id!)}`, token);
  });
});
