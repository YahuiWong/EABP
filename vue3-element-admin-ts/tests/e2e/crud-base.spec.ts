import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  loginByApi,
  selectFirstOption,
  waitForPageStable,
} from "./helpers/app";
import {
  ConfigItem,
  FeatureDefinition,
  LanguageItem,
  PageResult,
  TenantItem,
} from "./helpers/domain";

test.describe("base crud regression", () => {
  test("config crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("e2e-config");
    const configKey = `e2e.${unique}`;

    const existing = await apiGet<PageResult<ConfigItem>>(
      request,
      `${rootUrl}/api/app/config?keywords=e2e-config`,
      token,
    );
    for (const item of existing.items.filter(
      (x) => x.configName.includes("e2e-config") || x.configKey.includes("e2e-config"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/config?ids=${encodeURIComponent(item.id)}`,
        token,
      );
    }

    await page.goto("/#/system/config");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e-config");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "配置名称", unique);
    await fillField(dialog, "配置键", configKey);
    await fillField(dialog, "配置值", "value-a");
    await fillField(dialog, "备注", "crud-create");
    await dialog.getByRole("button", { name: "确 定" }).click({ force: true });
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    const configValueInput = dialog
      .locator(".el-form-item")
      .filter({ hasText: "配置值" })
      .locator('input:not([type="hidden"])')
      .last();
    await expect(configValueInput).toHaveValue("value-a");
    await configValueInput.fill("value-b");
    await dialog.getByRole("button", { name: "确 定" }).click({ force: true });
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    const configRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(configRow).toContainText("value-b");

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

  test("language crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("compose.language");

    const existing = await apiGet<LanguageItem[]>(
      request,
      `${rootUrl}/api/app/language-management?resource=E2E&culture=en`,
      token,
    );
    for (const item of existing.filter((x) => x.key.startsWith("compose.language"))) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/language-management?resource=${encodeURIComponent(item.resource)}&culture=${encodeURIComponent(item.culture)}&key=${encodeURIComponent(item.key)}`,
        token,
      );
    }

    await page.goto("/#/system/language");
    await waitForPageStable(page);
    await fillField(page, "Resource", "E2E");
    await fillField(page, "Culture", "en");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增词条" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Resource", "E2E");
    await fillField(dialog, "Culture", "en");
    await fillField(dialog, "Key", unique);
    await fillField(dialog, "Value", "value-a");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "Value", "value-b");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    const languageRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(languageRow).toContainText("value-b");

    await clickRowAction(page, unique, "删除");
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

  test("feature definition crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("compose.feature");

    const existing = await apiGet<FeatureDefinition[]>(
      request,
      `${rootUrl}/api/app/feature-management/definitions`,
      token,
    );
    for (const item of existing.filter((x) => x.key.startsWith("compose.feature"))) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/feature-management/definitions/${item.id}`,
        token,
      );
    }

    await page.goto("/#/system/feature");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增功能定义" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Key", unique);
    await fillField(dialog, "名称", `${unique}-name`);
    await fillField(dialog, "默认值", "false");
    await fillField(dialog, "描述", "crud-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const definitionTable = page.locator(".el-table__body-wrapper tbody").nth(1);
    const definitionRow = definitionTable.locator("tr").filter({ hasText: unique }).first();
    await expect(definitionRow).toBeVisible({ timeout: 15000 });

    await definitionRow.getByRole("button", { name: "编辑" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", `${unique}-edited`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(definitionRow).toContainText(`${unique}-edited`);

    await definitionRow.getByRole("button", { name: "删除" }).click();
    await page.reload();
    await waitForPageStable(page);
    const reloadedDefinitionTable = page.locator(".el-table__body-wrapper tbody").nth(1);
    await expect(reloadedDefinitionTable.locator("tr").filter({ hasText: unique })).toHaveCount(0, {
      timeout: 15000,
    });
  });

  test("tenant crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("e2e-tenant");

    const existing = await apiGet<PageResult<TenantItem>>(
      request,
      `${rootUrl}/api/app/tenant-management?name=e2e-tenant`,
      token,
    );
    for (const item of existing.items.filter((x) => x.name.startsWith("e2e-tenant"))) {
      await apiDelete(request, `${rootUrl}/api/app/tenant-management/${item.id}`, token);
    }

    await page.goto("/#/system/tenant");
    await waitForPageStable(page);
    await fillField(page, "租户名", "e2e-tenant");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增租户" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "租户名", unique);
    await fillField(dialog, "描述", "crud-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "描述", "crud-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    const tenantRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(tenantRow).toContainText("crud-updated");

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });
});
