import { expect, test } from "@playwright/test";
import {
  apiDelete,
  apiGet,
  apiPost,
  clickQuery,
  clickRowAction,
  confirmDangerAction,
  createRunId,
  createSafeRunId,
  expectRowHidden,
  expectRowVisible,
  fillField,
  getVisibleDialog,
  loginByApi,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import { CmsCategoryItem, CmsPageItem, NoticeItem, PageResult } from "./helpers/domain";

type CmsDatasetItem = {
  id: string;
  name: string;
  key: string;
  description?: string | null;
  fields: string[];
};

type CmsTemplateItem = {
  id: string;
  name: string;
  key: string;
  description?: string | null;
  cacheSeconds: number;
};

type CmsCommentItem = {
  id: string;
  memberId?: string;
  entityType: string;
  entityId: string;
  author: string;
  email?: string | null;
  content: string;
  isApproved: boolean;
};

type CmsRatingItem = {
  id: string;
  memberId?: string;
  entityType: string;
  entityId: string;
  score: number;
};

type CmsMemberItem = {
  id: string;
  displayName: string;
  email: string;
  isActive: boolean;
};

type CmsSiteRouteItem = {
  entityType: string;
  title: string;
  slug: string;
  routePath: string;
};

type CmsSiteRenderItem = {
  entityType: string;
  title: string;
  slug: string;
  routePath: string;
  htmlContent: string;
  publishedTime?: string | null;
};

test.describe("content crud regression", () => {
  test("cms category crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_cms_category");

    const existing = await apiGet<PageResult<CmsCategoryItem>>(
      request,
      `${rootUrl}/api/cms/cms-management/categories?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existing.items.filter((x) => x.name.includes(unique) || x.slug.includes(unique))) {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/categories/${item.id}`, token);
    }

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "分类" }).click();
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增分类" }).click();
    let dialog = await getVisibleDialog(page);
    await selectOption(page, dialog, "实体类型", "页面");
    await fillField(dialog, "名称", unique);
    await fillField(dialog, "Slug", unique);
    await fillField(dialog, "描述", "category-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "描述", "category-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

  test("cms page rich text publish flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createRunId("e2e-cms-page");
    const categoryName = createSafeRunId("e2e_cms_page_category");

    const existingPages = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${rootUrl}/api/cms/cms-management/pages?keyword=e2e-cms-page&skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existingPages.items.filter(
      (x) => x.slug.startsWith("e2e-cms-page") || x.title.startsWith("e2e-cms-page"),
    )) {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/pages/${item.id}`, token);
    }

    const category = await apiPost<CmsCategoryItem>(request, `${rootUrl}/api/cms/cms-management/categories`, token, {
      name: categoryName,
      slug: categoryName,
      entityType: "page",
      sort: 0,
      isEnabled: true,
    });

    try {
      await page.goto("/#/system/cms");
      await waitForPageStable(page);
      await page.getByRole("tab", { name: "页面" }).click();
      await fillField(page, "关键字", "e2e-cms-page");
      await clickQuery(page);

      await page.getByRole("button", { name: "新增页面" }).click();
      let dialog = await getVisibleDialog(page);
      await fillField(dialog, "标题", unique);
      await fillField(dialog, "Slug", unique);
      await selectOption(page, dialog, "分类", categoryName);
      await selectOption(page, dialog, "状态", "草稿");
      await fillField(dialog, "内容", "<p>crud-create</p>");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });
      await expectRowVisible(page, unique);

      await clickRowAction(page, unique, "发布");
      await clickQuery(page);
      await expectRowVisible(page, unique);
      await expect(page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: unique }).first()).toContainText("已发布");

      const publishedRoutes = await apiGet<CmsSiteRouteItem[]>(
        request,
        `${rootUrl}/api/cms/cms-management/site/routes`,
        token,
      );
      const publishedRoute = publishedRoutes.find((item) => item.slug === unique);
      expect(publishedRoute?.routePath).toBe(`/${unique}`);

      const publishedRender = await apiGet<CmsSiteRenderItem | null>(
        request,
        `${rootUrl}/api/cms/cms-management/site/pages/by-slug/${unique}`,
        token,
      );
      expect(publishedRender?.slug).toBe(unique);
      expect(publishedRender?.routePath).toBe(`/${unique}`);
      expect(publishedRender?.htmlContent).toContain("crud-create");
      expect(publishedRender?.publishedTime).toBeTruthy();

      const popupPromise = page.waitForEvent("popup");
      await clickRowAction(page, unique, "站点");
      const popup = await popupPromise;
      await popup.waitForLoadState("domcontentloaded");
      await expect(popup).toHaveURL(new RegExp(`/site/${unique}$`));
      await expect(popup.locator("body")).toContainText("crud-create");
      await popup.close();

      const createdPage = await apiGet<PageResult<CmsPageItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/pages?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const createdPageId = createdPage.items.find((x) => x.title === unique)?.id;
      expect(createdPageId).toBeTruthy();

      await clickRowAction(page, unique, "编辑");
      dialog = await getVisibleDialog(page);
      await selectOption(page, dialog, "状态", "已归档");
      await fillField(dialog, "内容", "<p>crud-updated</p>");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      const updatedPage = await apiGet<PageResult<CmsPageItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/pages?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const entity = updatedPage.items.find((x) => x.id === createdPageId);
      expect(entity?.content).toBe("<p>crud-updated</p>");
      expect(entity?.status).toBe(2);
      expect(entity?.isPublished).toBe(false);

      const archivedRoutes = await apiGet<CmsSiteRouteItem[]>(
        request,
        `${rootUrl}/api/cms/cms-management/site/routes`,
        token,
      );
      expect(archivedRoutes.some((item) => item.slug === unique)).toBe(false);

      const archivedRender = await apiGet<CmsSiteRenderItem | null>(
        request,
        `${rootUrl}/api/cms/cms-management/site/pages/by-slug/${unique}`,
        token,
      );
      expect(archivedRender).toBeNull();

      await clickRowAction(page, unique, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, unique);
    } finally {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/categories/${category.id}`, token).catch(() => undefined);
    }
  });

  test("cms dataset crud preview flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const datasetKey = createSafeRunId("e2e_cms_dataset");
    const pageSlug = createRunId("e2e-cms-dataset-page");

    const existingDatasets = await apiGet<PageResult<CmsDatasetItem>>(
      request,
      `${rootUrl}/api/cms/cms-management/datasets?keyword=${encodeURIComponent(datasetKey)}&skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existingDatasets.items.filter((x) => x.key.includes(datasetKey) || x.name.includes(datasetKey))) {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/datasets/${item.id}`, token);
    }

    const seededPage = await apiPost<CmsPageItem>(request, `${rootUrl}/api/cms/cms-management/pages`, token, {
      title: pageSlug,
      slug: pageSlug,
      content: `<p>${pageSlug}</p>`,
      excerpt: "dataset-preview",
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    try {
      await page.goto("/#/system/cms");
      await waitForPageStable(page);
      await page.getByRole("tab", { name: "数据集" }).click();
      await fillField(page, "关键字", datasetKey);
      await clickQuery(page);

      await page.getByRole("button", { name: "新增数据集" }).click();
      let dialog = await getVisibleDialog(page);
      await fillField(dialog, "名称", datasetKey);
      await fillField(dialog, "Key", datasetKey);
      await selectOption(page, dialog, "来源类型", "页面");
      await fillField(dialog, "最大条数", "5");
      await fillField(dialog, "字段列表", "title\nslug\nstatus");
      await fillField(dialog, "过滤条件 JSON", JSON.stringify({ keyword: pageSlug, status: "1" }));
      await fillField(dialog, "描述", "dataset-create");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });
      await expectRowVisible(page, datasetKey);

      await clickRowAction(page, datasetKey, "预览");
      let previewDialog = await getVisibleDialog(page);
      await expect(previewDialog).toContainText("数据集 Key");
      await expect(previewDialog).toContainText(datasetKey);
      await expect(previewDialog).toContainText("来源");
      await expect(previewDialog).toContainText("页面");
      await expect(previewDialog).toContainText("总数");
      await expect(previewDialog.locator(".el-table")).toContainText(pageSlug);
      await expect(previewDialog.getByRole("columnheader", { name: "title" })).toBeVisible();
      await expect(previewDialog.getByRole("columnheader", { name: "slug" })).toBeVisible();
      await expect(previewDialog.getByRole("columnheader", { name: "status" })).toBeVisible();
      await expect(previewDialog).toContainText(pageSlug);
      await previewDialog.getByRole("button", { name: "关闭" }).click().catch(() => undefined);
      await page.keyboard.press("Escape").catch(() => undefined);

      await clickRowAction(page, datasetKey, "编辑");
      dialog = await getVisibleDialog(page);
      await fillField(dialog, "描述", "dataset-updated");
      await fillField(dialog, "字段列表", "title\nslug");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      await clickRowAction(page, datasetKey, "预览");
      previewDialog = await getVisibleDialog(page);
      await expect(previewDialog.getByRole("columnheader", { name: "title" })).toBeVisible();
      await expect(previewDialog.getByRole("columnheader", { name: "slug" })).toBeVisible();
      await expect(previewDialog.getByRole("columnheader", { name: "status" })).toHaveCount(0);
      await expect(previewDialog.locator(".el-table")).toContainText(pageSlug);
      await previewDialog.getByRole("button", { name: "关闭" }).click().catch(() => undefined);
      await page.keyboard.press("Escape").catch(() => undefined);

      const datasetPage = await apiGet<PageResult<CmsDatasetItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/datasets?keyword=${encodeURIComponent(datasetKey)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const dataset = datasetPage.items.find((x) => x.key === datasetKey);
      expect(dataset?.description).toBe("dataset-updated");
      expect(dataset?.fields).toEqual(["title", "slug"]);

      await clickRowAction(page, datasetKey, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, datasetKey);
    } finally {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/pages/${seededPage.id}`, token).catch(() => undefined);
    }
  });

  test("cms member management should block disabled site interactions", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_cms_member");
    const pageSlug = createRunId("e2e-cms-member-page");
    const memberEmail = `${unique}@example.com`;

    const createdPage = await apiPost<CmsPageItem>(request, `${rootUrl}/api/cms/cms-management/pages`, token, {
      title: pageSlug,
      slug: pageSlug,
      content: `<p>${pageSlug}</p>`,
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    try {
      await apiPost<CmsCommentItem>(request, `${rootUrl}/api/cms/cms-management/site/comments`, token, {
        entityType: "page",
        slug: pageSlug,
        displayName: unique,
        email: memberEmail,
        content: `${unique}-seed-comment`,
      });

      await page.goto("/#/system/cms");
      await waitForPageStable(page);
      await page.getByRole("tab", { name: "会员" }).click();
      await fillField(page, "关键字", memberEmail);
      await clickQuery(page);
      await expectRowVisible(page, memberEmail);
      await clickRowAction(page, memberEmail, "编辑");

      let dialog = await getVisibleDialog(page);
      await dialog.locator(".el-switch").first().click({ force: true });
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      const memberList = await apiGet<PageResult<CmsMemberItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/members?keyword=${encodeURIComponent(memberEmail)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const member = memberList.items.find((item) => item.email === memberEmail);
      expect(member?.isActive).toBe(false);

      await clickQuery(page);
      await expectRowVisible(page, memberEmail);
      await expect(
        page.locator(".el-table__body-wrapper tbody tr").filter({ hasText: memberEmail }).first(),
      ).toContainText("否");

      const deniedResponse = await request.post(`${rootUrl}/api/cms/cms-management/site/comments`, {
        headers: {
          Authorization: `Bearer ${token}`,
          "Content-Type": "application/json",
        },
        data: {
          entityType: "page",
          slug: pageSlug,
          displayName: unique,
          email: memberEmail,
          content: `${unique}-denied-comment`,
        },
      });
      expect(deniedResponse.ok()).toBeTruthy();
      const deniedPayload = await deniedResponse.json();
      expect(deniedPayload.success).toBeFalsy();
      expect(String(deniedPayload.msg || deniedPayload.message || "")).toContain("已被禁用");

      const deniedRatingResponse = await request.post(`${rootUrl}/api/cms/cms-management/site/ratings`, {
        headers: {
          Authorization: `Bearer ${token}`,
          "Content-Type": "application/json",
        },
        data: {
          entityType: "page",
          slug: pageSlug,
          displayName: unique,
          email: memberEmail,
          score: 5,
        },
      });
      expect(deniedRatingResponse.ok()).toBeTruthy();
      const deniedRatingPayload = await deniedRatingResponse.json();
      expect(deniedRatingPayload.success).toBeFalsy();
      expect(String(deniedRatingPayload.msg || deniedRatingPayload.message || "")).toContain("已被禁用");
    } finally {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/pages/${createdPage.id}`, token).catch(() => undefined);
    }
  });

  test("cms comments and ratings admin flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_cms_interaction_admin");
    const pageSlug = createRunId("e2e-cms-interaction-admin-page");
    const commentAuthor = `${unique}-author`;
    const commentContent = `${unique}-comment`;
    const updatedCommentContent = `${unique}-comment-updated`;

    const createdPage = await apiPost<CmsPageItem>(request, `${rootUrl}/api/cms/cms-management/pages`, token, {
      title: pageSlug,
      slug: pageSlug,
      content: `<p>${pageSlug}</p>`,
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    try {
      const createdComment = await apiPost<CmsCommentItem>(request, `${rootUrl}/api/cms/cms-management/site/comments`, token, {
        entityType: "page",
        slug: pageSlug,
        displayName: commentAuthor,
        email: `${unique}@example.com`,
        content: commentContent,
      });
      const createdRating = await apiPost<CmsRatingItem>(request, `${rootUrl}/api/cms/cms-management/site/ratings`, token, {
        entityType: "page",
        slug: pageSlug,
        displayName: `${unique}-rater`,
        email: `${unique}-rater@example.com`,
        score: 4,
      });

      await page.goto("/#/system/cms");
      await waitForPageStable(page);

      await page.getByRole("tab", { name: "评论" }).click();
      await expect(page.getByText("站点评论默认进入待审核状态")).toBeVisible();
      await fillField(page, "关键字", commentContent);
      await clickQuery(page);
      await expectRowVisible(page, commentAuthor);
      await clickRowAction(page, commentAuthor, "通过");
      await waitForPageStable(page);

      await expect
        .poll(async () => {
          const updatedComments = await apiGet<PageResult<CmsCommentItem>>(
            request,
            `${rootUrl}/api/cms/cms-management/comments?keyword=${encodeURIComponent(commentContent)}&skipCount=1&maxResultCount=100`,
            token,
          );
          return updatedComments.items.find((item) => item.id === createdComment.id)?.isApproved ?? false;
        }, { timeout: 15000 })
        .toBe(true);

      let updatedComments = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/comments?keyword=${encodeURIComponent(commentContent)}&skipCount=1&maxResultCount=100`,
        token,
      );
      let updatedComment = updatedComments.items.find((item) => item.id === createdComment.id);
      expect(updatedComment?.isApproved).toBe(true);

      await clickRowAction(page, commentAuthor, "编辑");
      let dialog = await getVisibleDialog(page);
      await fillField(dialog, "内容", updatedCommentContent);
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      updatedComments = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/comments?keyword=${encodeURIComponent(updatedCommentContent)}&skipCount=1&maxResultCount=100`,
        token,
      );
      updatedComment = updatedComments.items.find((item) => item.id === createdComment.id);
      expect(updatedComment?.content).toBe(updatedCommentContent);
      expect(updatedComment?.isApproved).toBe(true);

      await clickRowAction(page, commentAuthor, "驳回");
      await waitForPageStable(page);
      await expect
        .poll(async () => {
          const refreshedComments = await apiGet<PageResult<CmsCommentItem>>(
            request,
            `${rootUrl}/api/cms/cms-management/comments?keyword=${encodeURIComponent(updatedCommentContent)}&skipCount=1&maxResultCount=100`,
            token,
          );
          return refreshedComments.items.find((item) => item.id === createdComment.id)?.isApproved ?? true;
        }, { timeout: 15000 })
        .toBe(false);
      updatedComments = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/comments?keyword=${encodeURIComponent(updatedCommentContent)}&skipCount=1&maxResultCount=100`,
        token,
      );
      updatedComment = updatedComments.items.find((item) => item.id === createdComment.id);
      expect(updatedComment?.isApproved).toBe(false);

      await clickRowAction(page, commentAuthor, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, commentAuthor);

      await page.getByRole("tab", { name: "评分" }).click();
      await clickQuery(page);
      await expectRowVisible(page, createdPage.id);
      await clickRowAction(page, createdPage.id, "编辑");
      dialog = await getVisibleDialog(page);
      await fillField(dialog, "评分", "5");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      const ratingList = await apiGet<PageResult<CmsRatingItem>>(
        request,
        `${rootUrl}/api/cms/cms-management/ratings?skipCount=1&maxResultCount=100`,
        token,
      );
      const updatedRating = ratingList.items.find((item) => item.id === createdRating.id);
      expect(updatedRating?.score).toBe(5);

      await clickRowAction(page, createdPage.id, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, createdPage.id);
    } finally {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/pages/${createdPage.id}`, token).catch(() => undefined);
    }
  });

  test("cms template crud render flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const templateKey = createSafeRunId("e2e_cms_template");
    const previewTitle = createRunId("e2e-cms-template-title");

    const existingTemplates = await apiGet<PageResult<CmsTemplateItem>>(
      request,
      `${rootUrl}/api/cms/cms-management/templates?keyword=${encodeURIComponent(templateKey)}&skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existingTemplates.items.filter((x) => x.key.includes(templateKey) || x.name.includes(templateKey))) {
      await apiDelete(request, `${rootUrl}/api/cms/cms-management/templates/${item.id}`, token);
    }

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "模板" }).click();
    await fillField(page, "关键字", templateKey);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增模板" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", templateKey);
    await fillField(dialog, "Key", templateKey);
    await selectOption(page, dialog, "模板类型", "页面模板");
    await fillField(dialog, "缓存秒数", "60");
    await fillField(dialog, "允许变量", "title\ncontent");
    await fillField(dialog, "样例模型 JSON", JSON.stringify({ title: previewTitle, content: "<p>template-preview</p>" }));
    await fillField(dialog, "描述", "template-create");
    await fillField(dialog, "模板内容", "<article><h1>{{ title }}</h1>{{ content }}</article>");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, templateKey);

    await clickRowAction(page, templateKey, "预览");
    let previewDialog = await getVisibleDialog(page);
    await expect(previewDialog).toContainText(previewTitle);
    await expect(previewDialog).toContainText("模板渲染预览");
    await page.keyboard.press("Escape").catch(() => undefined);

    await clickRowAction(page, templateKey, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "描述", "template-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const templatePage = await apiGet<PageResult<CmsTemplateItem>>(
      request,
      `${rootUrl}/api/cms/cms-management/templates?keyword=${encodeURIComponent(templateKey)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const template = templatePage.items.find((x) => x.key === templateKey);
    expect(template?.description).toBe("template-updated");
    expect(template?.cacheSeconds).toBe(60);

    await clickRowAction(page, templateKey, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, templateKey);
  });

  test("notice crud flow", async ({ page, request, baseURL }) => {
    const rootUrl = baseURL!;
    const { token } = await loginByApi(request, rootUrl);
    const unique = createSafeRunId("e2e_notice");

    const existing = await apiGet<PageResult<NoticeItem>>(
      request,
      `${rootUrl}/api/app/notice?skipCount=1&maxResultCount=100`,
      token,
    );
    for (const item of existing.items.filter(
      (x) => x.title.startsWith("e2e_notice") || x.title.startsWith("api-probe-notice"),
    )) {
      await apiDelete(
        request,
        `${rootUrl}/api/app/notice?ids=${encodeURIComponent(item.id)}`,
        token,
      );
    }

    await page.goto("/#/system/notice");
    await waitForPageStable(page);
    await fillField(page, "关键字", "e2e_notice");
    await clickQuery(page);

    await page.getByRole("button", { name: "新增" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "通知公告标题", unique);
    await selectOption(page, dialog, "通知类型", /./);
    await fillField(dialog, "通知内容", "crud-create");
    await dialog.getByRole("button", { name: "确 定" }).click({ force: true });
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const createdNoticePage = await apiGet<PageResult<NoticeItem>>(
      request,
      `${rootUrl}/api/app/notice?skipCount=1&maxResultCount=100&title=${encodeURIComponent(unique)}`,
      token,
    );
    const createdNoticeId = createdNoticePage.items.find((x) => x.title === unique)?.id;
    expect(createdNoticeId).toBeTruthy();

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    const noticeTitleInput = dialog.getByPlaceholder("请输入通知公告标题");
    await expect(noticeTitleInput).toHaveValue(unique);
    const noticeContentInput = dialog.getByPlaceholder("请输入通知内容");
    await expect(noticeContentInput).toHaveValue("crud-create");
    await noticeContentInput.fill("crud-updated");
    await noticeContentInput.press("Tab").catch(() => undefined);
    await dialog.getByText("停用").click();
    await dialog.getByRole("button", { name: "确 定" }).click({ force: true });
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const updatedNoticePage = await apiGet<PageResult<NoticeItem>>(
      request,
      `${rootUrl}/api/app/notice?skipCount=1&maxResultCount=100&title=${encodeURIComponent(unique)}`,
      token,
    );
    const updatedNotice =
      updatedNoticePage.items.find((x) => x.id === createdNoticeId) ??
      updatedNoticePage.items.find((x) => x.title.includes(unique));
    expect(updatedNotice?.content).toBe("crud-updated");
    expect(updatedNotice?.state).toBe(false);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });
});
