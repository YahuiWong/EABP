import { expect, test } from '@playwright/test';
import { apiDelete, apiGet, apiPost, createSafeRunId, loginByApi, waitForPageStable } from './helpers/app';

type NoticeItem = {
  id: string;
  title: string;
  content: string;
};

type PageResult<T> = {
  totalCount: number;
  items: T[];
};

test.describe('websocket notice regression', () => {
  test('creating a notice should push ReceiveNotice to logged-in admin', async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId('ws_notice');

    const existing = await apiGet<PageResult<NoticeItem>>(
      request,
      `${rootUrl}/api/app/notice?title=${encodeURIComponent(unique)}`,
      token,
    );
    for (const item of existing.items.filter((row) => row.title.includes(unique))) {
      await apiDelete(request, `${rootUrl}/api/app/notice?ids=${encodeURIComponent(item.id)}`, token);
    }

    await page.goto('/#/dashboard');
    await waitForPageStable(page);
    await page.waitForTimeout(2000);

    const title = `${unique}-title`;
    const content = `${unique}-content`;
    await apiPost(request, `${rootUrl}/api/app/notice`, token, {
      title,
      content,
      type: 0,
      orderNum: 0,
      state: true,
    });

    const notification = page.locator('.el-notification').filter({ hasText: title }).last();
    await expect(notification).toBeVisible({ timeout: 15000 });
    await expect(notification).toContainText(content);

    const created = await apiGet<PageResult<NoticeItem>>(
      request,
      `${rootUrl}/api/app/notice?title=${encodeURIComponent(unique)}`,
      token,
    );
    for (const item of created.items.filter((row) => row.title.includes(unique))) {
      await apiDelete(request, `${rootUrl}/api/app/notice?ids=${encodeURIComponent(item.id)}`, token);
    }
  });
});
