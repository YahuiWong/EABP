import { expect, test } from "@playwright/test";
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
  loginByApi,
  selectOption,
  waitForPageStable,
} from "./helpers/app";
import { CmsPageItem, PageResult } from "./helpers/domain";

const ADMIN_HOST_URL = "http://127.0.0.1:19001";
const GATEWAY_URL = "http://127.0.0.1:19000";
const CMS_HOST_URL = "http://127.0.0.1:19002";
const GATEWAY_CMS_PAGES = `${GATEWAY_URL}/api/cms/cms-management/pages`;
const CMS_DIRECT_PAGES = `${CMS_HOST_URL}/cms-management/pages`;
const GATEWAY_CMS_BLOGS = `${GATEWAY_URL}/api/cms/cms-management/blogs`;
const CMS_DIRECT_BLOGS = `${CMS_HOST_URL}/cms-management/blogs`;
const GATEWAY_CMS_TAGS = `${GATEWAY_URL}/api/cms/cms-management/tags`;
const CMS_DIRECT_TAGS = `${CMS_HOST_URL}/cms-management/tags`;
const GATEWAY_CMS_MENU_ITEMS = `${GATEWAY_URL}/api/cms/cms-management/menu-items`;
const CMS_DIRECT_MENU_ITEMS = `${CMS_HOST_URL}/cms-management/menu-items`;
const GATEWAY_CMS_BLOG_POSTS = `${GATEWAY_URL}/api/cms/cms-management/blog-posts`;
const CMS_DIRECT_BLOG_POSTS = `${CMS_HOST_URL}/cms-management/blog-posts`;
const GATEWAY_CMS_COMMENTS = `${GATEWAY_URL}/api/cms/cms-management/comments`;
const CMS_DIRECT_COMMENTS = `${CMS_HOST_URL}/cms-management/comments`;
const GATEWAY_CMS_MEDIA = `${GATEWAY_URL}/api/cms/cms-management/media`;
const CMS_DIRECT_MEDIA = `${CMS_HOST_URL}/cms-management/media`;

type CmsSummaryDto = {
  tenantId: string;
  pageCount: number;
  blogCount: number;
  postCount: number;
  menuCount: number;
  commentCount: number;
  tagCount: number;
  mediaCount: number;
};

type CmsBlogItem = {
  id: string;
  name: string;
  slug: string;
  description?: string | null;
};

type CmsTagItem = {
  id: string;
  name: string;
  slug: string;
};

type CmsMenuItem = {
  id: string;
  name: string;
  url: string;
  order: number;
};

type CmsBlogPostItem = {
  id: string;
  blogId: string;
  title: string;
  slug: string;
  content?: string | null;
};

type CmsCommentItem = {
  id: string;
  entityType: string;
  entityId: string;
  author: string;
  content?: string | null;
};

type CmsMediaItem = {
  id: string;
  fileName: string;
  blobName: string;
  mimeType: string;
  size: number;
};

test.describe("cross service regression", () => {
  test("admin ui through gateway should stay consistent with cms page service", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_sync");
    const slug = `${unique}-slug`;

    const grpcSummary = await apiGet<CmsSummaryDto>(
      request,
      `${ADMIN_HOST_URL}/api/app/grpc/cms/summary?tenantId=00000000-0000-0000-0000-000000000000`,
      token,
    );
    expect(grpcSummary.tenantId).toBe("00000000-0000-0000-0000-000000000000");
    expect(grpcSummary.pageCount).toBeGreaterThanOrEqual(0);

    const cleanupPages = async (base: string) => {
      const existing = await apiGet<PageResult<CmsPageItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter(
        (x) => x.title.includes(unique) || x.slug.includes(unique),
      )) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    await cleanupPages(GATEWAY_CMS_PAGES);
    await cleanupPages(CMS_DIRECT_PAGES);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增页面" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "标题", unique);
    await fillField(dialog, "Slug", slug);
    await fillField(dialog, "内容", "sync-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const gatewayCreated = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${GATEWAY_CMS_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsCreated = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${CMS_DIRECT_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const gatewayItem = gatewayCreated.items.find((x) => x.title === unique);
    const cmsItem = cmsCreated.items.find((x) => x.title === unique);
    expect(gatewayItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBe(gatewayItem?.id);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "内容", "sync-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const cmsUpdated = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${CMS_DIRECT_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.content).toBe("sync-updated");

    const gatewayUpdated = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${GATEWAY_CMS_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(gatewayUpdated.items.find((x) => x.id === gatewayItem?.id)?.content).toBe(
      "sync-updated",
    );

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);

    const gatewayDeleted = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${GATEWAY_CMS_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsDeleted = await apiGet<PageResult<CmsPageItem>>(
      request,
      `${CMS_DIRECT_PAGES}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(gatewayDeleted.items.some((x) => x.id === gatewayItem?.id)).toBe(false);
    expect(cmsDeleted.items.some((x) => x.id === cmsItem?.id)).toBe(false);
  });

  test("admin ui should keep cms blog resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_blog");
    const slug = `${unique}-slug`;

    const cleanupBlogs = async (base: string) => {
      const existing = await apiGet<PageResult<CmsBlogItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter(
        (x) => x.name.includes(unique) || x.slug.includes(unique),
      )) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    await cleanupBlogs(GATEWAY_CMS_BLOGS);
    await cleanupBlogs(CMS_DIRECT_BLOGS);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "博客" }).click();
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增博客" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", unique);
    await fillField(dialog, "Slug", slug);
    await fillField(dialog, "描述", "blog-sync-create");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const gatewayCreated = await apiGet<PageResult<CmsBlogItem>>(
      request,
      `${GATEWAY_CMS_BLOGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsCreated = await apiGet<PageResult<CmsBlogItem>>(
      request,
      `${CMS_DIRECT_BLOGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const gatewayItem = gatewayCreated.items.find((x) => x.name === unique);
    const cmsItem = cmsCreated.items.find((x) => x.name === unique);
    expect(gatewayItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBe(gatewayItem?.id);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "描述", "blog-sync-updated");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await clickQuery(page);
    await expectRowVisible(page, unique);

    const cmsUpdated = await apiGet<PageResult<CmsBlogItem>>(
      request,
      `${CMS_DIRECT_BLOGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.description).toBe(
      "blog-sync-updated",
    );

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);

    const cmsDeleted = await apiGet<PageResult<CmsBlogItem>>(
      request,
      `${CMS_DIRECT_BLOGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsDeleted.items.some((x) => x.id === cmsItem?.id)).toBe(false);
  });

  test("admin ui should keep cms tag resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_tag");
    const slug = `${unique}-slug`;

    const cleanupTags = async (base: string) => {
      const existing = await apiGet<PageResult<CmsTagItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter((x) => x.name.includes(unique) || x.slug.includes(unique))) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    await cleanupTags(GATEWAY_CMS_TAGS);
    await cleanupTags(CMS_DIRECT_TAGS);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "标签" }).click();
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增标签" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", unique);
    await fillField(dialog, "Slug", slug);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const gatewayCreated = await apiGet<PageResult<CmsTagItem>>(
      request,
      `${GATEWAY_CMS_TAGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsCreated = await apiGet<PageResult<CmsTagItem>>(
      request,
      `${CMS_DIRECT_TAGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const gatewayItem = gatewayCreated.items.find((x) => x.name === unique);
    const cmsItem = cmsCreated.items.find((x) => x.name === unique);
    expect(gatewayItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBe(gatewayItem?.id);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "Slug", `${slug}-updated`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const cmsUpdated = await apiGet<PageResult<CmsTagItem>>(
      request,
      `${CMS_DIRECT_TAGS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.slug).toBe(`${slug}-updated`);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

  test("admin ui should keep cms menu-item resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_menu");
    const url = `/${unique}`;

    const cleanupMenuItems = async (base: string) => {
      const existing = await apiGet<PageResult<CmsMenuItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter((x) => x.name.includes(unique) || x.url.includes(unique))) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    await cleanupMenuItems(GATEWAY_CMS_MENU_ITEMS);
    await cleanupMenuItems(CMS_DIRECT_MENU_ITEMS);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "菜单项" }).click();
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增菜单项" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "名称", unique);
    await fillField(dialog, "URL", url);
    await fillField(dialog, "排序", "10");
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const gatewayCreated = await apiGet<PageResult<CmsMenuItem>>(
      request,
      `${GATEWAY_CMS_MENU_ITEMS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsCreated = await apiGet<PageResult<CmsMenuItem>>(
      request,
      `${CMS_DIRECT_MENU_ITEMS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const gatewayItem = gatewayCreated.items.find((x) => x.name === unique);
    const cmsItem = cmsCreated.items.find((x) => x.name === unique);
    expect(gatewayItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBe(gatewayItem?.id);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "URL", `${url}-updated`);
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const cmsUpdated = await apiGet<PageResult<CmsMenuItem>>(
      request,
      `${CMS_DIRECT_MENU_ITEMS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.url).toBe(`${url}-updated`);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });


  test("admin ui should keep cms blog-post resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_post");
    const slug = `${unique}-slug`;

    const blog = await apiPost<CmsBlogItem>(request, GATEWAY_CMS_BLOGS, token, {
      name: `${unique}-blog`,
      slug: `${unique}-blog`,
      description: 'post-parent-blog',
      isActive: true,
    });

    const cleanupPosts = async (base: string) => {
      const existing = await apiGet<PageResult<CmsBlogPostItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter((x) => x.title.includes(unique) || x.slug.includes(unique))) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    try {
      await cleanupPosts(GATEWAY_CMS_BLOG_POSTS);
      await cleanupPosts(CMS_DIRECT_BLOG_POSTS);

      await page.goto("/#/system/cms");
      await waitForPageStable(page);
      await page.getByRole("tab", { name: "文章" }).click();
      await waitForPageStable(page);
      await fillField(page, "关键字", unique);
      await clickQuery(page);

      await page.getByRole("button", { name: "新增文章" }).click();
      let dialog = await getVisibleDialog(page);
      await selectOption(page, dialog, "博客", blog.name);
      await fillField(dialog, "标题", unique);
      await fillField(dialog, "Slug", slug);
      await fillField(dialog, "内容", "post-sync-create");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });
      await expectRowVisible(page, unique);

      const gatewayCreated = await apiGet<PageResult<CmsBlogPostItem>>(
        request,
        `${GATEWAY_CMS_BLOG_POSTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const cmsCreated = await apiGet<PageResult<CmsBlogPostItem>>(
        request,
        `${CMS_DIRECT_BLOG_POSTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const gatewayItem = gatewayCreated.items.find((x) => x.title === unique);
      const cmsItem = cmsCreated.items.find((x) => x.title === unique);
      expect(gatewayItem?.id).toBeTruthy();
      expect(cmsItem?.id).toBeTruthy();
      expect(cmsItem?.id).toBe(gatewayItem?.id);

      await clickRowAction(page, unique, "编辑");
      dialog = await getVisibleDialog(page);
      await fillField(dialog, "内容", "post-sync-updated");
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      const cmsUpdated = await apiGet<PageResult<CmsBlogPostItem>>(
        request,
        `${CMS_DIRECT_BLOG_POSTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.content).toBe('post-sync-updated');

      await clickRowAction(page, unique, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, unique);
    } finally {
      await apiDelete(request, `${GATEWAY_CMS_BLOGS}/${encodeURIComponent(blog.id)}`, token).catch(() => undefined);
    }
  });

  test("admin ui should keep cms comment resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_comment");

    const pageEntity = await apiPost<CmsPageItem>(request, GATEWAY_CMS_PAGES, token, {
      title: `${unique}-page`,
      slug: `${unique}-page`,
      content: 'comment-parent-page',
      isPublished: true,
    });

    const cleanupComments = async (base: string) => {
      const existing = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter((x) => x.author.includes(unique) || (x.content || '').includes(unique))) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    try {
      await cleanupComments(GATEWAY_CMS_COMMENTS);
      await cleanupComments(CMS_DIRECT_COMMENTS);

      await page.goto("/#/system/cms");
      await waitForPageStable(page);
      await page.getByRole("tab", { name: "评论" }).click();
      await waitForPageStable(page);
      await fillField(page, "关键字", unique);
      await clickQuery(page);

      await page.getByRole("button", { name: "新增评论" }).click();
      let dialog = await getVisibleDialog(page);
      await fillField(dialog, "实体类型", 'Page');
      await fillField(dialog, "实体ID", pageEntity.id);
      await fillField(dialog, "作者", unique);
      await fillField(dialog, "内容", `${unique}-content`);
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });
      await expectRowVisible(page, unique);

      const gatewayCreated = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${GATEWAY_CMS_COMMENTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const cmsCreated = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${CMS_DIRECT_COMMENTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      const gatewayItem = gatewayCreated.items.find((x) => x.author === unique);
      const cmsItem = cmsCreated.items.find((x) => x.author === unique);
      expect(gatewayItem?.id).toBeTruthy();
      expect(cmsItem?.id).toBeTruthy();
      expect(cmsItem?.id).toBe(gatewayItem?.id);

      await clickRowAction(page, unique, "编辑");
      dialog = await getVisibleDialog(page);
      await fillField(dialog, "内容", `${unique}-content-updated`);
      await dialog.getByRole("button", { name: "保存" }).click();
      await expect(dialog).toBeHidden({ timeout: 15000 });

      const cmsUpdated = await apiGet<PageResult<CmsCommentItem>>(
        request,
        `${CMS_DIRECT_COMMENTS}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );
      expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.content).toBe(`${unique}-content-updated`);

      await clickRowAction(page, unique, "删除");
      await confirmDangerAction(page);
      await clickQuery(page);
      await expectRowHidden(page, unique);
    } finally {
      await apiDelete(request, `${GATEWAY_CMS_PAGES}/${encodeURIComponent(pageEntity.id)}`, token).catch(() => undefined);
    }
  });

  test("admin ui should keep cms media resource consistent across gateway and direct host", async ({
    page,
    request,
  }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_media");
    const blobName = `${unique}/blob`;

    const cleanupMedia = async (base: string) => {
      const existing = await apiGet<PageResult<CmsMediaItem>>(
        request,
        `${base}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
        token,
      );

      for (const item of existing.items.filter((x) => x.fileName.includes(unique) || x.blobName.includes(unique))) {
        await apiDelete(request, `${base}/${encodeURIComponent(item.id)}`, token);
      }
    };

    await cleanupMedia(GATEWAY_CMS_MEDIA);
    await cleanupMedia(CMS_DIRECT_MEDIA);

    await page.goto("/#/system/cms");
    await waitForPageStable(page);
    await page.getByRole("tab", { name: "媒体" }).click();
    await waitForPageStable(page);
    await fillField(page, "关键字", unique);
    await clickQuery(page);

    await page.getByRole("button", { name: "新增媒体" }).click();
    let dialog = await getVisibleDialog(page);
    await fillField(dialog, "文件名", `${unique}.png`);
    await fillField(dialog, "对象名", blobName);
    await fillField(dialog, "MIME", 'image/png');
    await fillField(dialog, "大小", '123');
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });
    await expectRowVisible(page, unique);

    const gatewayCreated = await apiGet<PageResult<CmsMediaItem>>(
      request,
      `${GATEWAY_CMS_MEDIA}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const cmsCreated = await apiGet<PageResult<CmsMediaItem>>(
      request,
      `${CMS_DIRECT_MEDIA}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    const gatewayItem = gatewayCreated.items.find((x) => x.fileName.includes(unique));
    const cmsItem = cmsCreated.items.find((x) => x.fileName.includes(unique));
    expect(gatewayItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBeTruthy();
    expect(cmsItem?.id).toBe(gatewayItem?.id);

    await clickRowAction(page, unique, "编辑");
    dialog = await getVisibleDialog(page);
    await fillField(dialog, "大小", '456');
    await dialog.getByRole("button", { name: "保存" }).click();
    await expect(dialog).toBeHidden({ timeout: 15000 });

    const cmsUpdated = await apiGet<PageResult<CmsMediaItem>>(
      request,
      `${CMS_DIRECT_MEDIA}?keyword=${encodeURIComponent(unique)}&skipCount=1&maxResultCount=100`,
      token,
    );
    expect(cmsUpdated.items.find((x) => x.id === cmsItem?.id)?.size).toBe(456);

    await clickRowAction(page, unique, "删除");
    await confirmDangerAction(page);
    await clickQuery(page);
    await expectRowHidden(page, unique);
  });

});
