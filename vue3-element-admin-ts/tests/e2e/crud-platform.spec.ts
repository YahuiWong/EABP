import { expect, test, type APIRequestContext, type Locator, type Page } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createSafeRunId,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  loginByApi,
  loginWithPassword,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import { createMobile, type LoginLogItem } from "./helpers/domain";

type SettingGroupItem = {
  id: string;
  groupName: string;
  groupKey: string;
};

type SettingResolvedItem = {
  settingKey: string;
  effectiveValue: string;
  currentValue?: string;
};

type TenantRecord = {
  id: string;
  name: string;
};

type PageResult<T> = {
  totalCount: number;
  items: T[];
};

type AuditLogRecord = {
  id: string;
  eventType: number;
  severity: number;
  action: string;
  userName?: string;
  clientIp?: string;
  isSuccess: boolean;
  requestPath?: string;
  creationTime: string;
};

type FileRecord = {
  id: string;
  fileName: string;
  filePath: string;
  fileSize: number;
  creationTime: string;
};

type KeyedDefinitionRecord = {
  id: string;
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
};

type TextTemplateDefinitionRecord = {
  id: string;
  name: string;
  displayName: string;
  description?: string;
  isLayout: boolean;
  layout?: string;
  allowedVariables: string[];
  defaultCultureName: string;
};

type TextTemplateContentRecord = {
  id: string;
  templateName: string;
  cultureName: string;
  content: string;
  isInlineLocalized: boolean;
};

type ModuleCrudFlowConfig = {
  route: string;
  apiPath: string;
  uniquePrefix: string;
};

test.describe("platform module regression", () => {
  test("setting group and definition flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("setting");
    const groupKey = `group.${unique}`;
    const settingKey = `setting.${unique}`;

    const groups = await apiGet<SettingGroupItem[]>(
      request,
      `${rootUrl}/api/app/setting-management/group-list`,
      token,
    );
    for (const group of groups.filter((item) => item.groupKey === groupKey)) {
      await apiDelete(request, `${rootUrl}/api/app/setting-management/group/${group.id}`, token);
    }

    await page.goto("/#/system/setting");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "分组管理" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "分组名称", unique);
    await fillField(dialog, "分组键", groupKey);
    await fillField(dialog, "描述", "e2e-group");
    await dialog.getByRole("button", { name: "新增" }).click();
    await expect(
      dialog.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }).first(),
    ).toBeVisible({ timeout: 15000 });
    await dialog.locator(".el-dialog__headerbtn").click();
    await dialog.waitFor({ state: "hidden", timeout: 15000 }).catch(() => undefined);

    const groupTab = page.getByRole("tab").filter({ hasText: unique }).first();
    await groupTab.click();

    await page.getByRole("button", { name: "新增配置项" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "配置名称", unique);
    await fillField(dialog, "显示名称", `${unique}-display`);
    await fillField(dialog, "配置键", settingKey);
    await fillField(dialog, "默认值", "value-a");
    await fillField(dialog, "Global值", "value-a");
    await fillField(dialog, "描述", "e2e-setting");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const row = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: settingKey })
      .first();
    await expect(row).toBeVisible({ timeout: 15000 });
    await expect(row).toContainText("value-a");

    await row.getByRole("button", { name: "编辑项" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "Global值", "value-b");
    await fillField(dialog, "描述", "e2e-setting-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(row).toContainText("value-b");

    const currentScopeInput = row.locator('input:not([type="hidden"])').last();
    await currentScopeInput.fill("value-c");
    await row.getByRole("button", { name: "保存" }).click();
    await expect(row).toContainText("value-c");

    await row.getByRole("button", { name: "删除项" }).click();
    await confirmDangerAction(page);
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: settingKey }),
    ).toHaveCount(0, {
      timeout: 15000,
    });

    await page.getByRole("button", { name: "分组管理" }).click();
    dialog = await getVisibleDialog(page);
    const groupRow = dialog
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await groupRow.getByRole("button", { name: "删除" }).click();
    await confirmDangerAction(page);
    await expect(
      dialog.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }),
    ).toHaveCount(0, {
      timeout: 15000,
    });
  });

  test("saas plan subscription and quota flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("saas");
    const planCode = `plan-${unique}`;
    const tenantName = `tenant-${unique}`;

    const tenant = await apiPost<TenantRecord>(
      request,
      `${rootUrl}/api/app/tenant-management`,
      token,
      {
        name: tenantName,
        isActive: true,
        description: "saas-e2e",
      },
    );

    await page.goto("/#/system/saas");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增套餐" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Code", planCode);
    await fillField(dialog, "名称", `${unique}-plan`);
    await fillField(dialog, "描述", "saas-plan");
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
    ).toContainText(`${unique}-plan-updated`);

    await page.getByRole("tab", { name: "订阅管理" }).click();
    await page.locator('input[placeholder="TenantId(可选)"]:visible').fill(tenant.id);
    await clickQuery(page);
    await page.getByRole("button", { name: "新增订阅" }).click();
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "TenantId", tenant.id);
    await selectOption(page, dialog, "套餐", new RegExp(planCode));
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, tenant.id);

    let billingRecords = await apiGet<
      Array<{
        tenantId: string;
        planCode: string;
        action: string;
        amount: number;
        currency: string;
      }>
    >(request, `${rootUrl}/api/app/saas-management/billing-records?tenantId=${tenant.id}`, token);
    expect(
      billingRecords.some(
        (item) =>
          item.tenantId === tenant.id && item.planCode === planCode && item.action === "Subscribe",
      ),
    ).toBeTruthy();

    await clickRowAction(page, tenant.id, "暂停");
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: tenant.id }).first(),
    ).toContainText("Suspended");
    await clickRowAction(page, tenant.id, "启用");
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: tenant.id }).first(),
    ).toContainText("Active");

    billingRecords = await apiGet<
      Array<{
        tenantId: string;
        planCode: string;
        action: string;
        amount: number;
        currency: string;
      }>
    >(request, `${rootUrl}/api/app/saas-management/billing-records?tenantId=${tenant.id}`, token);
    expect(billingRecords.some((item) => item.action === "Status:Suspended")).toBeTruthy();
    expect(billingRecords.some((item) => item.action === "Status:Active")).toBeTruthy();

    await page.getByRole("tab", { name: "用量与配额" }).click();
    const usageInputs = page.locator('input:not([type="hidden"]):visible');
    await usageInputs.nth(0).fill(tenant.id);
    await usageInputs.nth(1).fill("3");
    await usageInputs.nth(2).fill("5");
    await usageInputs.nth(3).fill("120");
    await page.getByRole("button", { name: "上报用量" }).click();
    await page.getByRole("button", { name: "查询配额" }).click();
    const quotaDescriptions = page.locator(".el-descriptions").first();
    await expect(quotaDescriptions).toContainText(planCode);
    await expect
      .poll(async () => await quotaDescriptions.textContent(), { timeout: 15000 })
      .toContain("3/");
  });

  test("payment plan request and webhook flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("payment");
    const planCode = `pay-${unique}`;

    await page.goto("/#/system/payment");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增方案" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Code", planCode);
    await fillField(dialog, "名称", `${unique}-plan`);
    await fillField(dialog, "金额", "19");
    await fillField(dialog, "描述", "payment-plan");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, planCode);

    await page.getByRole("tab", { name: "支付请求" }).click();
    await page.getByRole("button", { name: "创建请求" }).click();
    dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "支付方案", new RegExp(planCode));
    await fillField(dialog, "金额", "29");
    await fillField(dialog, "Provider", "Mock");
    await dialog.getByRole("button", { name: "创建" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const requests = await apiGet<
      Array<{ id: string; orderNo: string; planCode: string; status: number }>
    >(
      request,
      `${rootUrl}/api/app/payment-management/requests?keyword=${encodeURIComponent(planCode)}`,
      token,
    );
    const paymentRequest = requests.find((item) => item.planCode === planCode);
    expect(paymentRequest?.id).toBeTruthy();
    expect(paymentRequest?.orderNo).toBeTruthy();
    await expectRowVisible(page, paymentRequest!.orderNo);

    await page.getByRole("tab", { name: "Webhook 日志" }).click();
    const externalTradeNo = `mock-trade-${unique}`;
    await fillField(page, "OrderNo", paymentRequest!.orderNo);
    await fillField(page, "Event", "payment.succeeded");
    await fillField(page, "TradeNo", externalTradeNo);
    await page.getByRole("button", { name: "模拟Webhook" }).click();

    await expect
      .poll(
        async () => {
          const webhookLogs = await apiGet<
            Array<{ provider: string; eventName: string; externalTradeNo?: string }>
          >(request, `${rootUrl}/api/app/payment-management/webhooks?provider=Mock`, token);
          return webhookLogs.some(
            (item) =>
              item.eventName === "payment.succeeded" &&
              item.provider === "Mock" &&
              item.externalTradeNo === externalTradeNo,
          );
        },
        { timeout: 15000 },
      )
      .toBeTruthy();

    await expect
      .poll(
        async () =>
          await apiGet<{
            id: string;
            orderNo: string;
            status: string;
            externalTradeNo?: string;
          }>(request, `${rootUrl}/api/app/payment-management/requests/${paymentRequest!.id}`, token),
        { timeout: 15000 },
      )
      .toMatchObject({
        status: "Paid",
        externalTradeNo,
      });
  });

  test("openiddict scope and client flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("oidc");
    const scopeName = `api.${unique}`;
    const clientId = `client-${unique}`;

    await page.goto("/#/system/openiddict");
    await waitForPageStable(page);

    await page.getByRole("tab", { name: "Scope" }).click();
    await page.getByRole("button", { name: "新增 Scope" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Name", scopeName);
    await fillField(dialog, "显示名", `${unique}-scope`);
    await fillField(dialog, "描述", "oidc-scope");
    await fillField(dialog, "资源", "resource-a,resource-b");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, scopeName);

    await page.getByRole("tab", { name: "客户端" }).click();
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
    expect(resetSecretMatch![1]).toHaveLength(32);
    await secretDialog.getByRole("button", { name: "确定" }).click();
    await expect(secretDialog).toBeHidden({ timeout: 15000 });

    const clients = await apiGet<
      Array<{
        id: string;
        clientId: string;
        clientName: string;
        allowedScopes: string[];
      }>
    >(
      request,
      `${rootUrl}/api/app/openiddict-management/clients?keyword=${encodeURIComponent(clientId)}`,
      token,
    );
    const savedClient = clients.find((item) => item.clientId === clientId);
    expect(savedClient?.id).toBeTruthy();
    expect(savedClient?.clientName).toContain("updated");
    expect(savedClient?.allowedScopes).toContain(scopeName);

    await clickRowAction(page, clientId, "删除");
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: clientId }),
    ).toHaveCount(0, { timeout: 15000 });

    await page.getByRole("tab", { name: "Scope" }).click();
    await clickRowAction(page, scopeName, "删除");
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: scopeName }),
    ).toHaveCount(0, { timeout: 15000 });
  });

  test("workflow definition flow", async ({ page, request, baseURL }) => {
    await runModuleDefinitionCrudFlow({
      page,
      request,
      rootUrl: baseURL!,
      config: {
        route: "/#/system/workflow",
        apiPath: "/api/app/workflow-management",
        uniquePrefix: "e2e_workflow",
      },
    });
  });

  test("bpm definition flow", async ({ page, request, baseURL }) => {
    await runModuleDefinitionCrudFlow({
      page,
      request,
      rootUrl: baseURL!,
      config: {
        route: "/#/system/bpm",
        apiPath: "/api/app/bpm-management",
        uniquePrefix: "e2e_bpm",
      },
    });
  });

  test("report definition flow", async ({ page, request, baseURL }) => {
    await runModuleDefinitionCrudFlow({
      page,
      request,
      rootUrl: baseURL!,
      config: {
        route: "/#/system/report",
        apiPath: "/api/app/report-management",
        uniquePrefix: "e2e_report",
      },
    });
  });

  test("text template definition content and render flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_tmpl");
    const updatedDisplayName = `${unique}_updated`;
    const updatedContent = "Hello {{Name}} from updated template";

    await cleanupTextTemplates(request, rootUrl, token, unique);

    await page.goto("/#/system/text-template");
    await waitForPageStable(page);

    await page.getByRole("button", { name: "新增定义" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "Name", unique);
    await fillField(dialog, "显示名", unique);
    await fillField(dialog, "允许变量", "Name");
    await fillField(dialog, "描述", "text-template-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    let definitions = await apiGet<TextTemplateDefinitionRecord[]>(
      request,
      `${rootUrl}/api/app/text-template-management/definitions?keyword=${encodeURIComponent(unique)}`,
      token,
    );
    let definition = definitions.find((item) => item.name === unique);
    expect(definition?.id).toBeTruthy();
    expect(definition?.allowedVariables).toContain("Name");

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "Name" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await expect(
      dialog
        .locator(".el-form-item")
        .filter({ hasText: "显示名" })
        .locator('input:not([type="hidden"])')
        .last(),
    ).toHaveValue(unique);
    await fillField(dialog, "显示名", updatedDisplayName);
    await fillField(dialog, "允许变量", "Name,Code");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }).first(),
    ).toContainText(updatedDisplayName);

    definitions = await apiGet<TextTemplateDefinitionRecord[]>(
      request,
      `${rootUrl}/api/app/text-template-management/definitions?keyword=${encodeURIComponent(unique)}`,
      token,
    );
    definition = definitions.find((item) => item.name === unique);
    expect(definition?.displayName).toBe(updatedDisplayName);
    expect(definition?.allowedVariables).toEqual(expect.arrayContaining(["Name", "Code"]));

    await page.getByRole("tab", { name: "模板内容" }).click();
    await waitForPageStable(page);
    await selectStandaloneOption(
      page,
      page.locator(".el-tab-pane:visible .el-select").first(),
      new RegExp(unique),
    );
    await waitForPageStable(page);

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

    const visibleContentRow = page
      .locator(".el-tab-pane:visible .el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(visibleContentRow).toBeVisible({ timeout: 15000 });
    await expect(visibleContentRow).toContainText("Hello {{Name}}");

    let contents = await apiGet<TextTemplateContentRecord[]>(
      request,
      `${rootUrl}/api/app/text-template-management/contents?templateName=${encodeURIComponent(unique)}`,
      token,
    );
    let content = contents.find(
      (item) => item.templateName === unique && item.cultureName === "zh-Hans",
    );
    expect(content?.id).toBeTruthy();

    await visibleContentRow.getByRole("button", { name: "编辑" }).click();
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
    await expect(visibleContentRow).toContainText(updatedContent);

    contents = await apiGet<TextTemplateContentRecord[]>(
      request,
      `${rootUrl}/api/app/text-template-management/contents?templateName=${encodeURIComponent(unique)}`,
      token,
    );
    content = contents.find(
      (item) => item.templateName === unique && item.cultureName === "zh-Hans",
    );
    expect(content?.content).toBe(updatedContent);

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
      "Hello Sample from updated template",
    );

    await cleanupTextTemplates(request, rootUrl, token, unique);
    definitions = await apiGet<TextTemplateDefinitionRecord[]>(
      request,
      `${rootUrl}/api/app/text-template-management/definitions?keyword=${encodeURIComponent(unique)}`,
      token,
    );
    expect(definitions.some((item) => item.name === unique)).toBeFalsy();
  });

  test("audit log query flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_audit");
    const action = `audit-${unique}`;

    await apiPost<null>(request, `${rootUrl}/api/app/audit-logging/record`, token, {
      eventType: 2,
      severity: 0,
      action,
      userName: unique,
      clientIp: "127.0.0.1",
      requestMethod: "POST",
      requestPath: "/e2e/audit",
      result: "ok",
      isSuccess: true,
    });

    await expect
      .poll(
        async () => {
          const data = await apiGet<PageResult<AuditLogRecord>>(
            request,
            `${rootUrl}/api/app/audit-logging?userName=${encodeURIComponent(unique)}&skipCount=0&maxResultCount=20`,
            token,
          );
          return data.items.some((item) => item.userName === unique && item.action === action);
        },
        { timeout: 15000 },
      )
      .toBeTruthy();

    await page.goto("/#/system/audit-log");
    await waitForPageStable(page);
    await page.getByPlaceholder("用户名").fill(unique);
    await clickQuery(page);

    const row = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(row).toBeVisible({ timeout: 15000 });
    await expect(row).toContainText(action);
    await expect(row).toContainText("127.0.0.1");
  });

  test("security login log query flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_loginlog");
    const phone = Number(createMobile(unique));

    await apiPost<null>(request, `${rootUrl}/api/app/account/register`, token, {
      userName: unique,
      password: "123456",
      phone,
    });

    await loginWithPassword(request, rootUrl, unique, "123456");

    await expect
      .poll(
        async () => {
          const data = await apiGet<PageResult<LoginLogItem>>(
            request,
            `${rootUrl}/api/app/login-log?loginUser=${encodeURIComponent(unique)}&skipCount=0&maxResultCount=20`,
            token,
          );
          return data.items.some((item) => item.loginUser === unique && (item.logMsg ?? "").includes("登录系统"));
        },
        { timeout: 15000 },
      )
      .toBeTruthy();

    await page.goto("/#/monitor/login-logs");
    await waitForPageStable(page);
    await page.getByPlaceholder("用户名").fill(unique);
    await clickQuery(page);

    const row = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: unique })
      .first();
    await expect(row).toBeVisible({ timeout: 15000 });
    await expect(row).toContainText("登录系统");
  });

  test("ldap ad setting configuration flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("ldap");
    const ldapUserName = "ldapviewer";

    const groups = await apiGet<SettingGroupItem[]>(
      request,
      `${rootUrl}/api/app/setting-management/tabs`,
      token,
    );
    const group = groups.find((item) => item.groupKey === "directory-auth");
    expect(group?.id).toBeTruthy();

    const users = await apiGet<PageResult<{ id: string; userName: string }>>(
      request,
      `${rootUrl}/api/app/user?keywords=${encodeURIComponent(ldapUserName)}&skipCount=0&maxResultCount=20`,
      token,
    );
    for (const user of users.items.filter((item) => item.userName === ldapUserName)) {
      await apiDelete(request, `${rootUrl}/api/app/user/${user.id}`, token);
    }
    await apiPost<null>(request, `${rootUrl}/api/app/account/register`, token, {
      userName: ldapUserName,
      password: "123456",
      phone: Number(createMobile(unique)),
    });

    const server = "openldap";
    const domain = "eabp.local";
    const port = "389";
    const bindDn = "cn=admin,dc=eabp,dc=local";
    const bindPassword = "admin";
    const baseDn = "dc=eabp,dc=local";
    const searchBase = "ou=users,dc=eabp,dc=local";

    await page.goto("/#/system/ldap-ad");
    await waitForPageStable(page);
    await fillField(page, "服务器地址", server);
    await fillField(page, "端口", port);
    await fillField(page, "Base DN", baseDn);
    await fillField(page, "搜索根 DN", searchBase);
    await fillField(page, "绑定账号 DN", bindDn);
    await fillField(page, "绑定密码", bindPassword);
    await fillField(page, "用户过滤器", "(uid={0})");
    await fillField(page, "域标识", domain);
    await page.getByRole("button", { name: "测试连接" }).click();
    await expect(page.locator("body")).toContainText(/绑定账号验证通过|compose 目录样例验证通过/);
    await page.getByRole("button", { name: "保存配置" }).click();
    await expect(page.locator("body")).toContainText("LDAP/AD 配置已保存");

    await page.getByPlaceholder("输入目录账号关键字，例如 ldapviewer").fill(ldapUserName);
    await page.getByRole("button", { name: "搜索目录用户" }).click();
    const searchRow = page
      .locator(".el-table__body-wrapper tbody tr")
      .filter({ hasText: ldapUserName })
      .first();
    await expect(searchRow).toBeVisible({ timeout: 15000 });
    await expect(searchRow).toContainText("已匹配本地用户");
    await expect(searchRow).toContainText("ldapviewer@eabp.local");

    await expect
      .poll(
        async () => {
          const resolved = await apiGet<{ items: SettingResolvedItem[] }>(
            request,
            `${rootUrl}/api/app/setting-management/group/${group!.id}/items?scope=0&includeSensitive=true`,
            token,
          );
          const valueMap = new Map(
            resolved.items.map((item) => [item.settingKey, item.currentValue ?? item.effectiveValue]),
          );
          return (
            valueMap.get("directory.auth.server") === server
            && valueMap.get("directory.auth.port") === port
            && valueMap.get("directory.auth.domain") === domain
            && valueMap.get("directory.auth.baseDn") === baseDn
            && valueMap.get("directory.auth.searchBase") === searchBase
          );
        },
        { timeout: 15000 },
      )
      .toBeTruthy();

    const refreshedUsers = await apiGet<PageResult<{ id: string; userName: string }>>(
      request,
      `${rootUrl}/api/app/user?keywords=${encodeURIComponent(ldapUserName)}&skipCount=0&maxResultCount=20`,
      token,
    );
    for (const user of refreshedUsers.items.filter((item) => item.userName === ldapUserName)) {
      await apiDelete(request, `${rootUrl}/api/app/user/${user.id}`, token);
    }
  });

  test("file management upload download and delete flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_file");
    const fileName = `${unique}.txt`;
    const fileContent = `hello-${unique}`;

    await cleanupFiles(request, rootUrl, token, unique);

    await page.goto("/#/system/file");
    await waitForPageStable(page);
    await page.locator('input[type="file"]').setInputFiles({
      name: fileName,
      mimeType: "text/plain",
      buffer: Buffer.from(fileContent, "utf8"),
    });
    await page.getByRole("button", { name: "上传" }).click();
    await expect(page.locator("body")).toContainText("上传成功");

    await page.getByPlaceholder("文件名关键字").fill(unique);
    await clickQuery(page);
    await expectRowVisible(page, fileName);

    let files = await apiGet<PageResult<FileRecord>>(
      request,
      `${rootUrl}/api/app/file?keyword=${encodeURIComponent(unique)}&skipCount=0&maxResultCount=20`,
      token,
    );
    const createdFile = files.items.find((item) => item.fileName === fileName);
    expect(createdFile?.id).toBeTruthy();
    expect(createdFile?.filePath).toContain(`/api/app/file/${createdFile!.id}`);

    const downloadResponsePromise = page.waitForResponse((response) => {
      return (
        response.url().includes(`/api/app/file/${createdFile!.id}`) && response.status() === 200
      );
    });
    await clickRowAction(page, fileName, "下载");
    await downloadResponsePromise;

    await clickRowAction(page, fileName, "删除");
    await confirmDangerAction(page);
    await expect(
      page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: fileName }),
    ).toHaveCount(0, { timeout: 15000 });

    files = await apiGet<PageResult<FileRecord>>(
      request,
      `${rootUrl}/api/app/file?keyword=${encodeURIComponent(unique)}&skipCount=0&maxResultCount=20`,
      token,
    );
    expect(files.items.some((item) => item.fileName === fileName)).toBeFalsy();
  });
});

async function runModuleDefinitionCrudFlow({
  page,
  request,
  rootUrl,
  config,
}: {
  page: Page;
  request: APIRequestContext;
  rootUrl: string;
  config: ModuleCrudFlowConfig;
}) {
  const { token } = await loginByApi(request, rootUrl);
  const key = createSafeRunId(config.uniquePrefix);
  const updatedName = `${key}_updated`;

  await cleanupKeyedDefinitions(request, rootUrl, token, config.apiPath, config.uniquePrefix);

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

  let records = await apiGet<KeyedDefinitionRecord[]>(
    request,
    `${rootUrl}${config.apiPath}`,
    token,
  );
  let record = records.find((item) => item.key === key);
  expect(record?.id).toBeTruthy();
  expect(record?.name).toBe(key);
  expect(record?.isEnabled).toBeTruthy();

  await clickRowAction(page, key, "编辑");
  dialog = await getVisibleDialog(page);
  await expect(
    dialog
      .locator(".el-form-item")
      .filter({ hasText: "Key" })
      .locator('input:not([type="hidden"])')
      .last(),
  ).toHaveValue(key);
  await expect(
    dialog
      .locator(".el-form-item")
      .filter({ hasText: "名称" })
      .locator('input:not([type="hidden"])')
      .last(),
  ).toHaveValue(key);
  await expect(
    dialog.locator(".el-form-item").filter({ hasText: "描述" }).locator("textarea").first(),
  ).toHaveValue(`${config.uniquePrefix}-create`);
  await setSwitchState(dialog, "启用", false);
  await fillField(dialog, "名称", updatedName);
  await fillField(dialog, "描述", `${config.uniquePrefix}-updated`);
  await dialog.getByRole("button", { name: "保存" }).click();
  await expect(dialog).toBeHidden({ timeout: 15000 });

  const row = page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: key }).first();
  await expect(row).toBeVisible({ timeout: 15000 });
  await expect(row).toContainText(updatedName);
  await expect(row).toContainText("否");

  records = await apiGet<KeyedDefinitionRecord[]>(request, `${rootUrl}${config.apiPath}`, token);
  record = records.find((item) => item.key === key);
  expect(record?.name).toBe(updatedName);
  expect(record?.description).toBe(`${config.uniquePrefix}-updated`);
  expect(record?.isEnabled).toBeFalsy();

  await clickRowAction(page, key, "删除");
  await expect(
    page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: key }),
  ).toHaveCount(0, { timeout: 15000 });

  records = await apiGet<KeyedDefinitionRecord[]>(request, `${rootUrl}${config.apiPath}`, token);
  expect(records.some((item) => item.key === key)).toBeFalsy();
}

async function cleanupKeyedDefinitions(
  request: APIRequestContext,
  rootUrl: string,
  token: string,
  apiPath: string,
  prefix: string,
) {
  const records = await apiGet<KeyedDefinitionRecord[]>(request, `${rootUrl}${apiPath}`, token);
  for (const item of records.filter((record) => record.key.startsWith(prefix))) {
    await apiDelete(request, `${rootUrl}${apiPath}?key=${encodeURIComponent(item.key)}`, token);
  }
}

async function cleanupTextTemplates(
  request: APIRequestContext,
  rootUrl: string,
  token: string,
  prefix: string,
) {
  const definitions = await apiGet<TextTemplateDefinitionRecord[]>(
    request,
    `${rootUrl}/api/app/text-template-management/definitions?keyword=${encodeURIComponent(prefix)}`,
    token,
  );
  for (const definition of definitions.filter((item) => item.name.startsWith(prefix))) {
    await apiDelete(
      request,
      `${rootUrl}/api/app/text-template-management/definitions/${definition.id}`,
      token,
    );
  }
}

async function cleanupFiles(
  request: APIRequestContext,
  rootUrl: string,
  token: string,
  keyword: string,
) {
  const files = await apiGet<PageResult<FileRecord>>(
    request,
    `${rootUrl}/api/app/file?keyword=${encodeURIComponent(keyword)}&skipCount=0&maxResultCount=100`,
    token,
  );
  for (const file of files.items.filter((item) => item.fileName.includes(keyword))) {
    await apiDelete(request, `${rootUrl}/api/app/file/${file.id}`, token);
  }
}

async function setSwitchState(container: Locator, label: string, checked: boolean) {
  const switchControl = container
    .locator(".el-form-item")
    .filter({ hasText: label })
    .locator('[role="switch"], .el-switch')
    .first();
  await expect(switchControl).toBeVisible();

  const ariaChecked = await switchControl.getAttribute("aria-checked");
  const isChecked =
    ariaChecked === "true" || (await switchControl.getAttribute("class"))?.includes("is-checked");
  if (isChecked !== checked) {
    await switchControl.click();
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
