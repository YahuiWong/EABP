using System.Text;
using System.Xml.Linq;
using E.ABP.Modules.Cms.Site.Web.Models;
using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Application.Contracts.IServices;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace E.ABP.Modules.Cms.Site.Web.Controllers;

public class CmsSiteController : AbpController
{
    private static readonly HashSet<string> ReservedPaths = ["favicon.ico"];
    private readonly ICmsManagementService _cmsManagementService;

    public CmsSiteController(ICmsManagementService cmsManagementService)
    {
        _cmsManagementService = cmsManagementService;
    }

    [HttpGet]
    public async Task<IActionResult> Home()
    {
        var homePage = await _cmsManagementService.RenderPublishedPageBySlugAsync("home");
        if (homePage is not null)
        {
            return await BuildPageViewAsync(homePage);
        }

        var routes = await _cmsManagementService.GetPublishedRoutesAsync();
        var firstPage = routes.FirstOrDefault(x => x.EntityType == CmsContentTypes.Page);
        if (firstPage is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        return Redirect(ToExternalPath(firstPage.RoutePath));
    }

    [HttpGet]
    public async Task<IActionResult> Page(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return await Home();
        }

        if (ReservedPaths.Contains(slug))
        {
            return NotFound();
        }

        var page = await _cmsManagementService.RenderPublishedPageBySlugAsync(slug);
        if (page is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        return await BuildPageViewAsync(page);
    }

    [HttpGet]
    public async Task<IActionResult> BlogPost(string slug)
    {
        var page = await _cmsManagementService.RenderPublishedBlogPostBySlugAsync(slug);
        if (page is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        return await BuildPageViewAsync(page);
    }

    [HttpPost("/site-interactions/comment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitComment([FromForm] CmsSiteCommentFormModel model)
    {
        await _cmsManagementService.SubmitSiteCommentAsync(new CmsSiteCommentCreateInput
        {
            EntityType = model.EntityType,
            Slug = model.Slug,
            DisplayName = model.DisplayName,
            Email = model.Email,
            Content = model.Content
        });
        TempData["CmsSiteMessage"] = "评论已提交，等待审核后展示。";
        return LocalRedirect(NormalizeReturnUrl(model.ReturnUrl, model.EntityType, model.Slug));
    }

    [HttpPost("/site-interactions/rating")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitRating([FromForm] CmsSiteRatingFormModel model)
    {
        await _cmsManagementService.SubmitSiteRatingAsync(new CmsSiteRatingUpsertInput
        {
            EntityType = model.EntityType,
            Slug = model.Slug,
            DisplayName = model.DisplayName,
            Email = model.Email,
            Score = model.Score
        });
        TempData["CmsSiteMessage"] = "评分已保存。";
        return LocalRedirect(NormalizeReturnUrl(model.ReturnUrl, model.EntityType, model.Slug));
    }

    [HttpGet]
    public async Task<IActionResult> Sitemap()
    {
        var routes = await _cmsManagementService.GetPublishedRoutesAsync();
        var baseUrl = GetBaseUrl();
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(ns + "urlset",
                routes.Select(route => new XElement(
                    ns + "url",
                    new XElement(ns + "loc", baseUrl.TrimEnd('/') + ToExternalPath(route.RoutePath)),
                    route.LastModifiedTime is null
                        ? null
                        : new XElement(ns + "lastmod", route.LastModifiedTime.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"))))));

        return Content(document.ToString(), "application/xml", Encoding.UTF8);
    }

    private async Task<IActionResult> BuildPageViewAsync(CmsSitePageRenderDto render)
    {
        var model = ToViewModel(render);
        model.Interaction = await _cmsManagementService.GetSiteInteractionSummaryAsync(render.EntityType, render.Slug);
        model.FlashMessage = TempData["CmsSiteMessage"]?.ToString();
        return View("Page", model);
    }

    private CmsSitePageViewModel ToViewModel(CmsSitePageRenderDto render)
    {
        var routePath = ToExternalPath(render.RoutePath);
        return new CmsSitePageViewModel
        {
            Title = render.Title,
            CanonicalUrl = GetBaseUrl().TrimEnd('/') + routePath,
            RoutePath = routePath,
            EntityType = render.EntityType,
            Slug = render.Slug,
            HtmlContent = render.HtmlContent,
            Excerpt = render.Excerpt,
            CoverImageUrl = render.CoverImageUrl,
            TemplateKey = render.TemplateKey,
            UsedCache = render.UsedCache,
            PublishedTimeText = render.PublishedTime?.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
        };
    }

    private string NormalizeReturnUrl(string? returnUrl, string entityType, string slug)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Uri.TryCreate(returnUrl, UriKind.Relative, out _))
        {
            return ToExternalPath(returnUrl!);
        }

        var path = string.Equals(entityType, CmsContentTypes.BlogPost, StringComparison.OrdinalIgnoreCase)
            ? $"/blog/{slug}"
            : $"/{slug}";
        return ToExternalPath(path);
    }

    private string ToExternalPath(string path)
    {
        var normalizedPath = string.IsNullOrWhiteSpace(path)
            ? "/"
            : path.StartsWith('/') ? path : "/" + path;
        var prefix = GetForwardedPrefix();
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return normalizedPath;
        }

        return normalizedPath.Equals(prefix, StringComparison.OrdinalIgnoreCase)
               || normalizedPath.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)
            ? normalizedPath
            : prefix + normalizedPath;
    }

    private string GetForwardedPrefix()
    {
        var prefix = Request.Headers["X-Forwarded-Prefix"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return string.Empty;
        }

        return prefix.StartsWith('/') ? prefix.TrimEnd('/') : "/" + prefix.TrimEnd('/');
    }

    private string GetBaseUrl()
    {
        return $"{Request.Scheme}://{Request.Host}";
    }
}

public class CmsSiteCommentFormModel
{
    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string ReturnUrl { get; set; } = string.Empty;
}

public class CmsSiteRatingFormModel
{
    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int Score { get; set; }

    public string ReturnUrl { get; set; } = string.Empty;
}
