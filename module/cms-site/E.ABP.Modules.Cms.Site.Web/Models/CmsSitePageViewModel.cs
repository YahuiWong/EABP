using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;

namespace E.ABP.Modules.Cms.Site.Web.Models;

public class CmsSitePageViewModel
{
    public string Title { get; set; } = string.Empty;

    public string CanonicalUrl { get; set; } = string.Empty;

    public string RoutePath { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string HtmlContent { get; set; } = string.Empty;

    public string? Excerpt { get; set; }

    public string? CoverImageUrl { get; set; }

    public string? TemplateKey { get; set; }

    public bool UsedCache { get; set; }

    public string? PublishedTimeText { get; set; }

    public string? FlashMessage { get; set; }

    public CmsSiteInteractionSummaryDto Interaction { get; set; } = new();
}
