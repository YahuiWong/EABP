using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;

namespace E.ABP.Modules.CmsManagement.Application.Services;

public partial class CmsManagementService
{
    [HttpGet]
    [Route("cms-management/site/pages/by-slug/{**slug}")]
    public async Task<CmsSitePageRenderDto?> RenderPublishedPageBySlugAsync(string slug)
    {
        var normalizedSlug = NormalizeSlug(slug);
        var page = await CurrentTenantQuery<CmsPage>()
            .FirstAsync(x => x.Slug == normalizedSlug && x.IsPublished && x.Status == CmsPublishStatus.Published);
        if (page is null)
        {
            return null;
        }

        var category = page.CategoryId.HasValue
            ? await CurrentTenantQuery<CmsCategory>().FirstAsync(x => x.Id == page.CategoryId.Value)
            : null;
        var routePath = BuildSiteRoutePath(CmsContentTypes.Page, page.Slug);
        var render = await RenderPublishedContentAsync(
            CmsContentTypes.Page,
            page.Title,
            page.Slug,
            routePath,
            page.Content,
            page.ContentJson,
            page.Excerpt,
            page.CoverImageUrl,
            category?.Name,
            category?.Slug,
            null,
            null,
            page.PublishedTime);

        return render;
    }

    [HttpGet]
    [Route("cms-management/site/blog-posts/by-slug/{**slug}")]
    public async Task<CmsSitePageRenderDto?> RenderPublishedBlogPostBySlugAsync(string slug)
    {
        var normalizedSlug = NormalizeSlug(slug);
        var post = await CurrentTenantQuery<CmsBlogPost>()
            .FirstAsync(x => x.Slug == normalizedSlug && x.IsPublished && x.Status == CmsPublishStatus.Published);
        if (post is null)
        {
            return null;
        }

        var category = post.CategoryId.HasValue
            ? await CurrentTenantQuery<CmsCategory>().FirstAsync(x => x.Id == post.CategoryId.Value)
            : null;
        var blog = await CurrentTenantQuery<CmsBlog>().FirstAsync(x => x.Id == post.BlogId);
        var routePath = BuildSiteRoutePath(CmsContentTypes.BlogPost, post.Slug);
        return await RenderPublishedContentAsync(
            CmsContentTypes.BlogPost,
            post.Title,
            post.Slug,
            routePath,
            post.Content,
            post.ContentJson,
            post.Excerpt,
            post.CoverImageUrl,
            category?.Name,
            category?.Slug,
            blog?.Name,
            blog?.Slug,
            post.PublishedTime);
    }

    [HttpGet]
    [Route("cms-management/site/routes")]
    public async Task<List<CmsSiteRouteDto>> GetPublishedRoutesAsync()
    {
        var pageRoutes = await CurrentTenantQuery<CmsPage>()
            .Where(x => x.IsPublished && x.Status == CmsPublishStatus.Published)
            .OrderByDescending(x => x.PublishedTime)
            .Select(x => new CmsSiteRouteDto
            {
                EntityType = CmsContentTypes.Page,
                Title = x.Title,
                Slug = x.Slug,
                RoutePath = "/" + x.Slug,
                LastModifiedTime = x.LastModificationTime ?? x.PublishedTime ?? x.CreationTime
            })
            .ToListAsync();

        var postRoutes = await CurrentTenantQuery<CmsBlogPost>()
            .Where(x => x.IsPublished && x.Status == CmsPublishStatus.Published)
            .OrderByDescending(x => x.PublishedTime)
            .Select(x => new CmsSiteRouteDto
            {
                EntityType = CmsContentTypes.BlogPost,
                Title = x.Title,
                Slug = x.Slug,
                RoutePath = "/blog/" + x.Slug,
                LastModifiedTime = x.LastModificationTime ?? x.PublishedTime ?? x.CreationTime
            })
            .ToListAsync();

        return pageRoutes
            .Concat(postRoutes)
            .OrderBy(x => x.RoutePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<CmsSitePageRenderDto> RenderPublishedContentAsync(
        string entityType,
        string title,
        string slug,
        string routePath,
        string content,
        string? contentJson,
        string? excerpt,
        string? coverImageUrl,
        string? categoryName,
        string? categorySlug,
        string? blogName,
        string? blogSlug,
        DateTime? publishedTime)
    {
        var template = await FindDefaultPublicTemplateAsync();
        if (template is null)
        {
            return new CmsSitePageRenderDto
            {
                EntityType = entityType,
                Title = title,
                Slug = slug,
                RoutePath = routePath,
                HtmlContent = content,
                Excerpt = excerpt,
                CoverImageUrl = coverImageUrl,
                PublishedTime = publishedTime
            };
        }

        var render = await RenderTemplateWithModelAsync(
            template,
            BuildPublishedContentModel(
                entityType,
                title,
                slug,
                routePath,
                content,
                contentJson,
                excerpt,
                coverImageUrl,
                categoryName,
                categorySlug,
                blogName,
                blogSlug,
                publishedTime));

        return new CmsSitePageRenderDto
        {
            EntityType = entityType,
            Title = title,
            Slug = slug,
            RoutePath = routePath,
            HtmlContent = render.Content,
            Excerpt = excerpt,
            CoverImageUrl = coverImageUrl,
            TemplateKey = render.TemplateKey,
            UsedCache = render.UsedCache,
            PublishedTime = publishedTime
        };
    }

    private async Task<CmsTemplate?> FindDefaultPublicTemplateAsync()
    {
        var query = CurrentTenantQuery<CmsTemplate>()
            .Where(x => x.TemplateType == CmsTemplateTypes.Page && x.IsEnabled);

        var template = await query.FirstAsync(x => x.IsDefault);
        if (template is not null)
        {
            return template;
        }

        return await query.OrderByDescending(x => x.CreationTime).FirstAsync();
    }

    private static Dictionary<string, string> BuildPublishedContentModel(
        string entityType,
        string title,
        string slug,
        string routePath,
        string content,
        string? contentJson,
        string? excerpt,
        string? coverImageUrl,
        string? categoryName,
        string? categorySlug,
        string? blogName,
        string? blogSlug,
        DateTime? publishedTime)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["entityType"] = entityType,
            ["title"] = title,
            ["slug"] = slug,
            ["routePath"] = routePath,
            ["content"] = content,
            ["contentJson"] = contentJson ?? string.Empty,
            ["excerpt"] = excerpt ?? string.Empty,
            ["coverImageUrl"] = coverImageUrl ?? string.Empty,
            ["categoryName"] = categoryName ?? string.Empty,
            ["categorySlug"] = categorySlug ?? string.Empty,
            ["blogName"] = blogName ?? string.Empty,
            ["blogSlug"] = blogSlug ?? string.Empty,
            ["publishedTime"] = publishedTime?.ToString("O") ?? string.Empty
        };
    }

    private static string BuildSiteRoutePath(string entityType, string slug)
    {
        return string.Equals(entityType, CmsContentTypes.BlogPost, StringComparison.OrdinalIgnoreCase)
            ? $"/blog/{slug}"
            : $"/{slug}";
    }
}
