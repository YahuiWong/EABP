import { expect, test, type Locator, type Page } from "@playwright/test";
import {
  clickQuery,
  clickRowAction,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  getVisibleDrawer,
  selectOption,
  waitForPageStable,
} from "../helpers/app";
import { loginThroughUi } from "../helpers/user-journey";

type KeyedModuleConfig = {
  route: string;
  uniquePrefix: string;
};

const keyedModules: KeyedModuleConfig[] = [
  { route: "/#/system/workflow", uniquePrefix: "dom_workflow" },
  { route: "/#/system/bpm", uniquePrefix: "dom_bpm" },
  { route: "/#/system/report", uniquePrefix: "dom_report" },
];

test.describe("admin pure ui regression", () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test.beforeEach(async ({ page }) => {
    await loginThroughUi(page);
  });

  test("menu create edit backfill and delete stay healthy through pure ui", async ({ page }) => {
    const unique = createSafeRunId("dom_menu");
    const editedName = `${unique}_edited`;
    const routeName = `DomMenu${Date.now()}`;
    const routePath = unique.toLowerCase();

    await page.goto("/#/system/menu/index");
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let drawer = await getVisibleDrawer(page);
    await fillField(drawer, "菜单名称", unique);
    await fillField(drawer, "路由名称", routeName);
    await fillField(drawer, "路由路径", routePath);
    await fillField(drawer, "组件路径", "system/config/index");
    await drawer.getByRole("button", { name: "确 定" }).click();
    await expect(drawer).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    drawer = await getVisibleDrawer(page);
    await expect(
      drawer
        .locator(".el-form-item")
        .filter({ hasText: "菜单名称" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    const routeNameInput = drawer
      .locator(".el-form-item")
      .filter({ hasText: "路由名称" })
      .locator('input:not([type="hidden"])')
      .last();
    if (await routeNameInput.count()) {
      await expect(routeNameInput).toHaveValue(routeName);
    }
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

    await clickRowAction(page, editedName, "删除");
    await confirmIfPrompted(page);
    await clickQuery(page);
    await expectRowHidden(page, editedName);
  });

  test("setting group and definition can complete full pure ui lifecycle", async ({ page }) => {
    const unique = createSafeRunId("dom_setting");
    const groupKey = `group.${unique}`;
    const settingKey = `setting.${unique}`;

    await page.goto("/#/system/setting");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "分组管理" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "分组名称", unique);
    await fillField(dialog, "分组键", groupKey);
    await fillField(dialog, "描述", "dom-group");
    await dialog.getByRole("button", { name: "新增" }).click();

    const groupRow = dialog
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(groupRow).toBeVisible({ timeout: 15000 });
    await dialog.locator(".el-dialog__headerbtn").click();
    await dialog.waitFor({ state: "hidden", timeout: 15000 }).catch(() => undefined);

    await page.getByRole("tab").filter({ hasText: unique }).first().click();
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增配置项" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "配置名称", unique);
    await fillField(dialog, "显示名称", `${unique}-display`);
    await fillField(dialog, "配置键", settingKey);
    await fillField(dialog, "默认值", "value-a");
    await fillField(dialog, "Global值", "value-a");
    await fillField(dialog, "描述", "dom-setting");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const row = page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: settingKey }).first();
    await expect(row).toBeVisible({ timeout: 15000 });
    await expect(row).toContainText("value-a");

    await row.getByRole("button", { name: "编辑项" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "Global值", "value-b");
    await fillField(dialog, "描述", "dom-setting-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(row).toContainText("value-b");

    const currentScopeInput = row.locator('input:not([type="hidden"])').last();
    await currentScopeInput.fill("value-c");
    await row.getByRole("button", { name: "保存" }).click();
    await expect(row).toContainText("value-c");

    await row.getByRole("button", { name: "删除项" }).click();
    await confirmIfPrompted(page);
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: settingKey }),
    ).toHaveCount(0, { timeout: 15000 });

    await page.getByRole("button", { name: "分组管理" }).click();
    dialog = await getVisibleDialog(page);
    const groupDialogRow = dialog
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await groupDialogRow.getByRole("button", { name: "删除" }).click();
    await confirmIfPrompted(page);
    await expect(
      dialog.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }),
    ).toHaveCount(0, { timeout: 15000 });
  });

  test("workflow bpm and report definitions can be managed through pure ui", async ({ page }) => {
    for (const config of keyedModules) {
      await test.step(config.route, async () => {
        await runKeyedDefinitionUiFlow(page, config);
      });
    }
  });

  test("text template definition content render and delete stay healthy through pure ui", async ({
    page,
  }) => {
    const unique = createSafeRunId("dom_tmpl");
    const updatedDisplayName = `${unique}_updated`;
    const updatedContent = "Hello {{Name}} from pure ui template";

    await page.goto("/#/system/text-template");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增定义" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Name", unique);
    await fillField(dialog, "显示名", unique);
    await fillField(dialog, "允许变量", "Name");
    await fillField(dialog, "描述", "dom-template");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "Name" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "显示名", updatedDisplayName);
    await fillField(dialog, "允许变量", "Name,Code");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const definitionRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(definitionRow).toContainText(updatedDisplayName);

    await page.getByRole("tab", { name: "模板内容" }).click();
    await waitForPageStable(page);
    await selectStandaloneOption(
      page,
      page.locator(".el-tab-pane:visible .el-select").first(),
      new RegExp(unique),
    );

    await page.getByRole("button", { name: "新增内容" }).click();
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "Template" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "内容", "Hello {{Name}}");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    let contentRow = page
      .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(contentRow).toBeVisible({ timeout: 15000 });
    await expect(contentRow).toContainText("Hello {{Name}}");

    await contentRow.getByRole("button", { name: "编辑" }).click();
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "Culture" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue("zh-Hans");
    await fillField(dialog, "内容", updatedContent);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    contentRow = page
      .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(contentRow).toContainText(updatedContent);

    await page.getByRole("tab", { name: "模板渲染" }).click();
    await waitForPageStable(page);
    await selectStandaloneOption(
      page,
      page.locator(".el-tab-pane:visible .el-select").first(),
      new RegExp(unique),
    );
    await fillField(page.locator(".el-tab-pane:visible").first(), "文化", "zh-Hans");
    await fillField(
      page.locator(".el-tab-pane:visible").first(),
      "模型(JSON)",
      '{"Name":"Sample","Code":"123456"}',
    );
    await page.getByRole("button", { name: "渲染" }).click();
    await expect(page.locator(".el-alert:visible")).toContainText("渲染完成");
    await expect(page.locator(".el-tab-pane:visible textarea[readonly]").last()).toHaveValue(
      "Hello Sample from pure ui template",
    );

    await page.getByRole("tab", { name: "模板内容" }).click();
    await waitForPageStable(page);
    contentRow = page
      .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await contentRow.getByRole("button", { name: "删除" }).click();
    await confirmIfPrompted(page);
    await expect(
      page.locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr").filter({ hasText: unique }),
    ).toHaveCount(0, { timeout: 15000 });

    await page.getByRole("tab", { name: "模板定义" }).click();
    await waitForPageStable(page);
    await clickRowAction(page, unique, "删除");
    await confirmIfPrompted(page);
    await expectRowHidden(page, unique);
  });

  test("openiddict scope and client can complete pure ui lifecycle", async ({ page }) => {
    const unique = createSafeRunId("dom_oidc");
    const scopeName = `api.${unique}`;
    const clientId = `client-${unique}`;

    await page.goto("/#/system/openiddict");
    await waitForPageStable(page);

    await page.getByRole("tab", { name: "Scope" }).click();
    await waitForPageStable(page);
    await page.getByRole("button", { name: "新增 Scope" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Name", scopeName);
    await fillField(dialog, "显示名", `${unique}-scope`);
    await fillField(dialog, "描述", "dom-oidc-scope");
    await fillField(dialog, "资源", "resource-a,resource-b");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, scopeName);

    await page.getByRole("tab", { name: "客户端" }).click();
    await waitForPageStable(page);
    await page.getByRole("button", { name: "新增客户端" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "ClientId", clientId);
    await fillField(dialog, "名称", `${unique}-client`);
    await fillField(dialog, "ClientSecret", "secret123");
    await fillField(dialog, "RedirectUris", "http://127.0.0.1:3000/callback");
    await fillField(dialog, "Permissions", "Endpoints.Authorization,Endpoints.Token");
    await selectOption(page, dialog, "AllowedScopes", new RegExp(scopeName));
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, clientId);

    await clickRowAction(page, clientId, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", `${unique}-client-updated`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: clientId }).first(),
    ).toContainText("client-updated");

    await clickRowAction(page, clientId, "重置密钥");
    const secretDialog = page.locator(".el-message-box:visible").last();
    await expect(secretDialog).toBeVisible({ timeout: 15000 });
    const secretText = await secretDialog.textContent();
    const resetSecretMatch = secretText?.match(/新密钥：([A-Za-z0-9]+)/);
    expect(resetSecretMatch?.[1]).toBeTruthy();
    expect(resetSecretMatch?.[1]).toHaveLength(32);
    await secretDialog.getByRole("button", { name: "确定" }).click();
    await expect(secretDialog).toBeHidden({ timeout: 15000 });

    await clickRowAction(page, clientId, "删除");
    await confirmIfPrompted(page);
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: clientId }),
    ).toHaveCount(0, { timeout: 15000 });

    await page.getByRole("tab", { name: "Scope" }).click();
    await waitForPageStable(page);
    await clickRowAction(page, scopeName, "删除");
    await confirmIfPrompted(page);
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: scopeName }),
    ).toHaveCount(0, { timeout: 15000 });
  });

  test("tenant saas subscription and quota flow can complete through pure ui", async ({
    page,
  }) => {
    test.setTimeout(120_000);

    const unique = createSafeRunId("dom_saas");
    const tenantName = `tenant-${unique}`;
    const planCode = `plan-${unique}`;

    await page.goto("/#/system/tenant");
    await waitForPageStable(page);
    await fillField(page, "租户名", tenantName);
    await clickQuery(page);
    await page.getByRole("button", { name: "新增租户" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "租户名", tenantName);
    await fillField(dialog, "描述", "dom-saas-tenant");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, tenantName);

    await clickRowAction(page, tenantName, "配置");
    const selectedTenantTag = page
      .locator(".el-card")
      .filter({ hasText: "当前配置目标租户" })
      .locator(".el-tag")
      .filter({ hasText: tenantName })
      .first();
    await expect(selectedTenantTag).toBeVisible({ timeout: 15000 });
    const tenantId = (await selectedTenantTag.textContent())?.match(/\(([0-9a-fA-F-]{36})\)/)?.[1];
    expect(tenantId).toBeTruthy();

    await page.goto("/#/system/saas");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增套餐" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "Code", planCode);
    await fillField(dialog, "名称", `${unique}-plan`);
    await fillField(dialog, "描述", "dom-saas-plan");
    await fillField(dialog, "价格", "99");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, planCode);

    await clickRowAction(page, planCode, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", `${unique}-plan-updated`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: planCode }).first(),
    ).toContainText("plan-updated");

    await page.getByRole("tab", { name: "订阅管理" }).click();
    await waitForPageStable(page);
    await page.locator('input[placeholder="TenantId(可选)"]:visible').fill(tenantId!);
    await clickQuery(page);
    await page.getByRole("button", { name: "新增订阅" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "TenantId", tenantId!);
    await selectOption(page, dialog, "套餐", new RegExp(planCode));
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, tenantId!);

    const subscriptionRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: tenantId! })
      .first();
    await clickRowAction(page, tenantId!, "暂停");
    await expect(subscriptionRow).toContainText("Suspended");
    await clickRowAction(page, tenantId!, "启用");
    await expect(subscriptionRow).toContainText("Active");

    await page.getByRole("tab", { name: "用量与配额" }).click();
    await waitForPageStable(page);
    await page.locator('input[placeholder="TenantId"]:visible').fill(tenantId!);
    const numberInputs = page.locator(".el-input-number input:visible");
    await numberInputs.nth(0).fill("3");
    await numberInputs.nth(1).fill("5");
    await numberInputs.nth(2).fill("120");
    await page.getByRole("button", { name: "上报用量" }).click();
    await page.getByRole("button", { name: "查询配额" }).click();
    const quotaDescriptions = page.locator(".el-descriptions").first();
    await expect(quotaDescriptions).toContainText(planCode);
    await expect(quotaDescriptions).toContainText("3/10");
  });

  test("payment plan request and webhook flow can complete through pure ui", async ({
    page,
  }) => {
    test.setTimeout(120_000);

    const unique = createSafeRunId("dom_pay");
    const planCode = `pay-${unique}`;
    const externalTradeNo = `trade-${unique}`;

    await page.goto("/#/system/payment");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增方案" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Code", planCode);
    await fillField(dialog, "名称", `${unique}-plan`);
    await fillField(dialog, "金额", "19");
    await fillField(dialog, "描述", "dom-payment-plan");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, planCode);

    await page.getByRole("tab", { name: "支付请求" }).click();
    await waitForPageStable(page);
    await page.getByRole("button", { name: "创建请求" }).click();
    dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "支付方案", new RegExp(planCode));
    await fillField(dialog, "金额", "29");
    await fillField(dialog, "Provider", "Mock");
    await dialog.getByRole("button", { name: "创建" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    await page.locator('input[placeholder="订单号/计划/Provider"]:visible').fill(planCode);
    await clickQuery(page);
    const requestRow = page
      .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
      .filter({ hasText: planCode })
      .first();
    await expect(requestRow).toBeVisible({ timeout: 15000 });
    await expect(requestRow).toContainText("Pending");
    const orderNo = (await requestRow.locator("td").first().textContent())?.trim();
    expect(orderNo).toBeTruthy();

    await page.getByRole("tab", { name: "Webhook 日志" }).click();
    await waitForPageStable(page);
    await fillField(page, "OrderNo", orderNo!);
    await fillField(page, "Event", "payment.succeeded");
    await fillField(page, "TradeNo", externalTradeNo);
    await page.getByRole("button", { name: "模拟Webhook" }).click();
    await page.getByRole("button", { name: "刷新日志" }).click();
    await expect(
      page
        .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
        .filter({ hasText: externalTradeNo })
        .first(),
    ).toBeVisible({ timeout: 15000 });

    await page.getByRole("tab", { name: "支付请求" }).click();
    await waitForPageStable(page);
    await page.locator('input[placeholder="订单号/计划/Provider"]:visible').fill(planCode);
    await clickQuery(page);
    await expect(requestRow).toContainText("Paid");
    await expect(requestRow).toContainText(externalTradeNo);
  });

  test("file management upload download and delete stay healthy through pure ui", async ({
    page,
  }) => {
    const unique = createSafeRunId("dom_file");
    const fileName = `${unique}.txt`;
    const fileContent = `hello-${unique}`;

    await page.goto("/#/system/file");
    await waitForPageStable(page);

    await page.locator('input[type="file"]').first().setInputFiles({
      name: fileName,
      mimeType: "text/plain",
      buffer: Buffer.from(fileContent, "utf8"),
    });
    await page.getByRole("button", { name: "上传" }).click();
    await expect(page.locator("body")).toContainText("上传成功");

    await page.getByPlaceholder("文件名关键字").fill(unique);
    await clickQuery(page);
    await expectRowVisible(page, fileName);

    const downloadPromise = page.waitForEvent("download");
    await clickRowAction(page, fileName, "下载");
    const download = await downloadPromise;
    await expect(download.suggestedFilename()).toBe(fileName);

    await clickRowAction(page, fileName, "删除");
    await confirmIfPrompted(page);
    await expectRowHidden(page, fileName);
  });
});

async function runKeyedDefinitionUiFlow(page: Page, config: KeyedModuleConfig) {
  const key = createSafeRunId(config.uniquePrefix);
  const updatedName = `${key}_updated`;

  await page.goto(config.route);
  await waitForPageStable(page);

  await page.getByRole("button", { name: "新增" }).click();
  let dialog = await getVisibleDialog(page);
  await fillField(dialog, "Key", key);
  await fillField(dialog, "名称", key);
  await fillField(dialog, "描述", `${config.uniquePrefix}-create`);
  await dialog.getByRole("button", { name: "保存" }).click();
  await expect(dialog).toBeHidden({ timeout: 15000 });
  await expectRowVisible(page, key);

  await clickRowAction(page, key, "编辑");
  dialog = await getVisibleDialog(page);
  await expect(
    dialog
      .locator(".el-form-item")
      .filter({ hasText: "Key" })
      .locator('input:not([type="hidden"])')
      .last(),
  ).toHaveValue(key);
  await fillField(dialog, "名称", updatedName);
  await fillField(dialog, "描述", `${config.uniquePrefix}-updated`);
  await dialog.getByRole("button", { name: "保存" }).click();
  await expect(dialog).toBeHidden({ timeout: 15000 });

  const row = page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: key }).first();
  await expect(row).toBeVisible({ timeout: 15000 });
  await expect(row).toContainText(updatedName);

  await clickRowAction(page, key, "删除");
  await confirmIfPrompted(page);
  await expectRowHidden(page, key);
}

async function confirmIfPrompted(page: Page) {
  const messageBox = page.locator(".el-message-box:visible").last();
  if ((await messageBox.count()) === 0) {
    return;
  }

  const confirmButton = messageBox.getByRole("button", { name: "确定" }).last();
  if (await confirmButton.isVisible().catch(() => false)) {
    await confirmButton.click();
    await messageBox.waitFor({ state: "hidden", timeout: 10000 }).catch(() => undefined);
  }
}

async function selectStandaloneOption(page: Page, trigger: Locator, optionText: string | RegExp) {
  await expect(trigger).toBeVisible();
  await trigger.click();

  const popper = page.locator(".el-popper:visible").last();
  await expect(popper).toBeVisible();

  const option = popper
    .locator(".el-select-dropdown__item:visible, .el-tree-node__content:visible")
    .filter({ hasText: optionText })
    .first();
  await expect(option).toBeVisible();
  await option.click();
  await page.keyboard.press("Tab").catch(() => undefined);
  await popper.waitFor({ state: "hidden", timeout: 3000 }).catch(() => undefined);
}
