import { expect, test } from "@playwright/test";
import { apiDelete, apiGet, apiPost, createRunId, createSafeRunId, loginByApi } from "./helpers/app";
import { PageResult } from "./helpers/domain";

const ADMIN_HOST_URL = process.env.PLAYWRIGHT_ADMIN_URL || "http://127.0.0.1:19001";
const CMS_HOST_URL = process.env.PLAYWRIGHT_CMS_URL || "http://127.0.0.1:19002";
const CMS_SITE_HOST_URL = process.env.PLAYWRIGHT_CMS_SITE_URL || "http://127.0.0.1:19005";
const GATEWAY_SITE_URL = process.env.PLAYWRIGHT_GATEWAY_SITE_URL || "http://127.0.0.1:19000/site";

type CmsPageItem = {
  id: string;
  title: string;
  slug: string;
};

type CmsBlogItem = {
  id: string;
  name: string;
  slug: string;
};

type CmsBlogPostItem = {
  id: string;
  title: string;
  slug: string;
};

async function cleanupPages(request: Parameters<typeof apiGet>[0], token: string, keyword: string) {
  const existing = await apiGet<PageResult<CmsPageItem>>(
    request,
    `${CMS_HOST_URL}/cms-management/pages?keyword=${encodeURIComponent(keyword)}&skipCount=1&maxResultCount=20`,
    token,
  );
  for (const item of existing.items) {
    await apiDelete(request, `${CMS_HOST_URL}/cms-management/pages/${item.id}`, token).catch(() => undefined);
  }
}

async function cleanupBlogs(request: Parameters<typeof apiGet>[0], token: string, keyword: string) {
  const existing = await apiGet<PageResult<CmsBlogItem>>(
    request,
    `${CMS_HOST_URL}/cms-management/blogs?keyword=${encodeURIComponent(keyword)}&skipCount=1&maxResultCount=20`,
    token,
  );
  for (const item of existing.items) {
    await apiDelete(request, `${CMS_HOST_URL}/cms-management/blogs/${item.id}`, token).catch(() => undefined);
  }
}

async function cleanupPosts(request: Parameters<typeof apiGet>[0], token: string, keyword: string) {
  const existing = await apiGet<PageResult<CmsBlogPostItem>>(
    request,
    `${CMS_HOST_URL}/cms-management/blog-posts?keyword=${encodeURIComponent(keyword)}&skipCount=1&maxResultCount=20`,
    token,
  );
  for (const item of existing.items) {
    await apiDelete(request, `${CMS_HOST_URL}/cms-management/blog-posts/${item.id}`, token).catch(() => undefined);
  }
}

test.describe("cms site rendering regression", () => {
  test("direct host and gateway should render published page and blog post", async ({ page, request }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_site");
    const pageSlug = createRunId("site-page");
    const blogSlug = createSafeRunId("site_blog");
    const postSlug = createRunId("site-post");

    await cleanupPages(request, token, pageSlug);
    await cleanupPosts(request, token, postSlug);
    await cleanupBlogs(request, token, blogSlug);

    const createdPage = await apiPost<CmsPageItem>(request, `${CMS_HOST_URL}/cms-management/pages`, token, {
      title: `${unique}-page`,
      slug: pageSlug,
      content: `<p>${unique} direct-page</p>`,
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    const createdBlog = await apiPost<CmsBlogItem>(request, `${CMS_HOST_URL}/cms-management/blogs`, token, {
      name: `${unique}-blog`,
      slug: blogSlug,
      isActive: true,
    });

    const createdPost = await apiPost<CmsBlogPostItem>(request, `${CMS_HOST_URL}/cms-management/blog-posts`, token, {
      blogId: createdBlog.id,
      title: `${unique}-post`,
      slug: postSlug,
      content: `<p>${unique} direct-post</p>`,
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    try {
      await page.goto(`${CMS_SITE_HOST_URL}/${pageSlug}`);
      await expect(page).toHaveTitle(new RegExp(unique));
      await expect(page.locator("body")).toContainText(`${unique} direct-page`);
      await expect(page.locator("body")).toContainText(`Route: /${pageSlug}`);
      await expect(page.locator("body")).toContainText("Template: default-page");

      await page.goto(`${GATEWAY_SITE_URL}/${pageSlug}`);
      await expect(page.locator("body")).toContainText(`${unique} direct-page`);
      await expect(page.locator("body")).toContainText(`Route: /${pageSlug}`);

      await page.goto(`${CMS_SITE_HOST_URL}/blog/${postSlug}`);
      await expect(page.locator("body")).toContainText(`${unique} direct-post`);
      await expect(page.locator("body")).toContainText(`Route: /blog/${postSlug}`);

      await page.goto(`${GATEWAY_SITE_URL}/blog/${postSlug}`);
      await expect(page.locator("body")).toContainText(`${unique} direct-post`);
      await expect(page.locator("body")).toContainText(`Route: /blog/${postSlug}`);

      const directSitemap = await request.get(`${CMS_SITE_HOST_URL}/sitemap.xml`);
      expect(directSitemap.ok()).toBeTruthy();
      const directSitemapText = await directSitemap.text();
      expect(directSitemapText).toContain(`/${pageSlug}`);
      expect(directSitemapText).toContain(`/blog/${postSlug}`);

      const gatewaySitemap = await request.get(`${GATEWAY_SITE_URL}/sitemap.xml`);
      expect(gatewaySitemap.ok()).toBeTruthy();
      const gatewaySitemapText = await gatewaySitemap.text();
      expect(gatewaySitemapText).toContain(`/${pageSlug}`);
      expect(gatewaySitemapText).toContain(`/blog/${postSlug}`);
    } finally {
      await apiDelete(request, `${CMS_HOST_URL}/cms-management/blog-posts/${createdPost.id}`, token).catch(() => undefined);
      await apiDelete(request, `${CMS_HOST_URL}/cms-management/blogs/${createdBlog.id}`, token).catch(() => undefined);
      await apiDelete(request, `${CMS_HOST_URL}/cms-management/pages/${createdPage.id}`, token).catch(() => undefined);
    }
  });

  test("gateway should support rating and comment submissions with redirect back to site page", async ({ page, request }) => {
    const { token } = await loginByApi(request, ADMIN_HOST_URL);
    const unique = createSafeRunId("e2e_cms_interaction");
    const pageSlug = createRunId("site-interaction-page");
    const commentContent = `${unique} comment body`;

    await cleanupPages(request, token, pageSlug);

    const createdPage = await apiPost<CmsPageItem>(request, `${CMS_HOST_URL}/cms-management/pages`, token, {
      title: `${unique}-page`,
      slug: pageSlug,
      content: `<p>${unique} interaction-page</p>`,
      status: 1,
      isPublished: true,
      tagIds: [],
      mediaIds: [],
    });

    try {
      await page.goto(`${GATEWAY_SITE_URL}/${pageSlug}`);
      await expect(page.locator("body")).toContainText(`Route: /${pageSlug}`);
      await expect(page.locator("body")).toContainText("基于 0 条评分");
      await expect(page.locator("body")).toContainText("还没有评论");

      const ratingForm = page.locator('form[action="/site-interactions/rating"]');
      await ratingForm.locator('input[name="DisplayName"]').fill("Gateway User");
      await ratingForm.locator('input[name="Email"]').fill("gateway.user@example.com");
      await ratingForm.locator('select[name="Score"]').selectOption("4");
      await ratingForm.getByRole("button", { name: "提交评分" }).click();

      await expect(page).toHaveURL(new RegExp(`/site/${pageSlug}$`));
      await expect(page.locator(".site-flash")).toContainText("评分已保存");
      await expect(page.locator("body")).toContainText("基于 1 条评分");
      await expect(page.locator(".rating-card__score")).toContainText("4.0");

      const commentForm = page.locator('form[action="/site-interactions/comment"]');
      await commentForm.locator('input[name="DisplayName"]').fill("Gateway User");
      await commentForm.locator('input[name="Email"]').fill("gateway.user@example.com");
      await commentForm.locator('textarea[name="Content"]').fill(commentContent);
      await commentForm.getByRole("button", { name: "发表评论" }).click();

      await expect(page).toHaveURL(new RegExp(`/site/${pageSlug}$`));
      await expect(page.locator(".site-flash")).toContainText("评论已提交");
      await expect(page.locator("body")).toContainText("评论提交后需经审核通过才会公开显示");
      await expect(page.locator("body")).toContainText("还没有评论");
      await expect(page.locator("body")).not.toContainText(commentContent);

      const commentListResponse = await request.get(
        `${CMS_HOST_URL}/cms-management/comments?keyword=${encodeURIComponent(commentContent)}&skipCount=1&maxResultCount=20`,
        { headers: { Authorization: `Bearer ${token}` } },
      );
      expect(commentListResponse.ok()).toBeTruthy();
      const commentPayload = await commentListResponse.json();
      const pendingComment = (commentPayload?.data?.items ?? commentPayload?.items ?? []).find(
        (item: { id: string; content?: string; isApproved?: boolean }) => item.content === commentContent,
      );
      expect(pendingComment).toBeTruthy();
      expect(pendingComment?.isApproved).toBeFalsy();

      const approveResponse = await request.post(`${CMS_HOST_URL}/cms-management/comments/${pendingComment!.id}/approve`, {
        headers: { Authorization: `Bearer ${token}` },
      });
      expect(approveResponse.ok()).toBeTruthy();

      await page.goto(`${CMS_SITE_HOST_URL}/${pageSlug}`);
      await expect(page.locator(".rating-card__score")).toContainText("4.0");
      await expect(page.locator(".comment-list")).toContainText(commentContent);
    } finally {
      await apiDelete(request, `${CMS_HOST_URL}/cms-management/pages/${createdPage.id}`, token).catch(() => undefined);
    }
  });
});
