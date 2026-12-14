import { expect, test, type Locator, type Page } from '@playwright/test';

type PageDefinition = {
  path: string;
  text: RegExp;
  openCreate?: boolean;
};

const protectedPages: PageDefinition[] = [
  { path: '/#/dashboard', text: /工作台|快捷入口|消息通知/ },
  { path: '/#/profile', text: /账号信息|安全设置/ },
  { path: '/#/my-notice', text: /我的通知/ },
  { path: '/#/system/user', text: /用户管理/, openCreate: true },
  { path: '/#/system/role', text: /角色管理/, openCreate: true },
  { path: '/#/system/menu/index', text: /菜单管理/, openCreate: true },
  { path: '/#/system/dept/index', text: /部门管理/, openCreate: true },
  { path: '/#/system/post/index', text: /岗位管理/, openCreate: true },
  { path: '/#/system/dict', text: /字典管理/, openCreate: true },
  { path: '/#/system/config', text: /参数设置/, openCreate: true },
  { path: '/#/system/notice', text: /通知公告/, openCreate: true },
  { path: '/#/system/tenant', text: /租户管理/, openCreate: true },
  { path: '/#/system/feature', text: /功能管理/, openCreate: true },
  { path: '/#/system/language', text: /多语言管理/, openCreate: true },
  { path: '/#/system/setting', text: /设置管理/ },
  { path: '/#/system/workflow', text: /工作流管理/, openCreate: true },
  { path: '/#/system/bpm', text: /BPM管理/, openCreate: true },
  { path: '/#/system/report', text: /报表管理/, openCreate: true },
  { path: '/#/system/saas', text: /SaaS管理/, openCreate: true },
  { path: '/#/system/payment', text: /支付管理/, openCreate: true },
  { path: '/#/system/openiddict', text: /OpenIddict管理/, openCreate: true },
  { path: '/#/system/text-template', text: /文本模板管理/, openCreate: true },
  { path: '/#/system/cms', text: /CMS管理/, openCreate: true },
  { path: '/#/system/chat', text: /聊天管理|聊天发送/, openCreate: true },
];

test.describe('public page smoke', () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test('login page renders', async ({ page }) => {
    await page.goto('/#/login');
    await expect(page.getByRole('heading', { name: '欢迎登录' })).toBeVisible();
    await expect(page.getByRole('tab', { name: '账号登录' })).toBeVisible();
  });
});

test.describe('protected page smoke', () => {
  for (const pageDefinition of protectedPages) {
    test(`page ${pageDefinition.path} renders and basic actions are available`, async ({ page }) => {
      await page.goto(pageDefinition.path);
      await waitForPageStable(page);
      await expect(page).toHaveURL(new RegExp(escapeForRegex(pageDefinition.path)));
      await expect(page.locator('body')).toContainText(pageDefinition.text);
      await assertNoFatalPageError(page);

      await triggerSearchIfPresent(page);

      if (pageDefinition.openCreate) {
        await openCreateDialogIfPresent(page);
      }
    });
  }
});

async function waitForPageStable(page: Page) {
  await page.waitForLoadState('domcontentloaded');
  await page.waitForLoadState('networkidle');
  const loadingMask = page.locator('.el-loading-mask');
  if ((await loadingMask.count()) > 0) {
    await loadingMask.last().waitFor({ state: 'hidden', timeout: 10000 }).catch(() => undefined);
  }
}

async function assertNoFatalPageError(page: Page) {
  await expect(page.locator('.el-result, .error-page, .not-found, .forbidden')).toHaveCount(0);
  await expect(page.locator('body')).not.toContainText(/页面不存在|无权限访问|系统出错|Request failed|Internal Server Error/);
}

async function triggerSearchIfPresent(page: Page) {
  const searchButtons = page.getByRole('button', { name: /查询|搜索/ });
  if ((await searchButtons.count()) === 0) {
    return;
  }

  const button = searchButtons.first();
  if (!(await button.isVisible())) {
    return;
  }

  await button.click();
  await page.waitForTimeout(300);
}

async function openCreateDialogIfPresent(page: Page) {
  const createButton = await findFirstVisible([
    page.getByRole('button', { name: /新增|新建|创建|添加/ }),
    page.locator('button, .el-button').filter({ hasText: /新增|新建|创建|添加/ }),
  ]);

  if (!createButton) {
    return;
  }

  await createButton.click();

  const dialog = page.locator('.el-dialog:visible, .el-drawer:visible').last();
  if ((await dialog.count()) === 0) {
    await page.keyboard.press('Escape').catch(() => undefined);
    return;
  }

  await expect(dialog).toBeVisible();
  const closeButton = await findFirstVisible([
    dialog.getByRole('button', { name: /取消|关闭|取 消/ }),
    dialog.locator('.el-dialog__headerbtn, .el-drawer__close-btn'),
  ]);

  if (closeButton) {
    await closeButton.click();
  } else {
    await page.keyboard.press('Escape');
  }

  await dialog.waitFor({ state: 'hidden', timeout: 10000 }).catch(() => undefined);
}

async function findFirstVisible(locators: Locator[]) {
  for (const locator of locators) {
    const count = await locator.count();
    for (let i = 0; i < count; i += 1) {
      const candidate = locator.nth(i);
      if (await candidate.isVisible().catch(() => false)) {
        return candidate;
      }
    }
  }
  return null;
}

function escapeForRegex(input: string) {
  return input.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}
