using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;

public class CmsQueryInput : PagedAndSortedResultRequestDto
{
    public string? Keyword { get; set; }

    public string? EntityType { get; set; }

    public CmsPublishStatus? Status { get; set; }
}

public abstract class CmsContentUpsertInput
{
    public Guid? CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? ContentJson { get; set; }

    public string? Excerpt { get; set; }

    public string? CoverImageUrl { get; set; }

    public CmsPublishStatus? Status { get; set; }

    public bool IsPublished { get; set; }

    public List<Guid> TagIds { get; set; } = [];

    public List<Guid> MediaIds { get; set; } = [];
}

public abstract class CmsContentDto : EntityDto<Guid>
{
    public Guid? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? ContentJson { get; set; }

    public string? Excerpt { get; set; }

    public string? CoverImageUrl { get; set; }

    public CmsPublishStatus Status { get; set; }

    public bool IsPublished { get; set; }

    public DateTime? PublishedTime { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }

    public List<Guid> TagIds { get; set; } = [];

    public List<Guid> MediaIds { get; set; } = [];
}

public class CmsCategoryUpsertInput
{
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Sort { get; set; }

    public bool IsEnabled { get; set; } = true;
}

public class CmsCategoryDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Sort { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsPageUpsertInput : CmsContentUpsertInput
{
}

public class CmsPageDto : CmsContentDto
{
}

public class CmsBlogUpsertInput
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CmsBlogDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsBlogPostUpsertInput : CmsContentUpsertInput
{
    public Guid BlogId { get; set; }
}

public class CmsBlogPostDto : CmsContentDto
{
    public Guid BlogId { get; set; }

    public string? BlogName { get; set; }
}

public class CmsTemplateUpsertInput
{
    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string TemplateType { get; set; } = string.Empty;

    public string Engine { get; set; } = "simple-html";

    public string Content { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? LayoutKey { get; set; }

    public int CacheSeconds { get; set; } = 300;

    public bool IsEnabled { get; set; } = true;

    public bool IsDefault { get; set; }

    public string? SampleModelJson { get; set; }

    public List<string> DatasetKeys { get; set; } = [];

    public List<string> AllowedVariables { get; set; } = [];
}

public class CmsTemplateDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string TemplateType { get; set; } = string.Empty;

    public string Engine { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? LayoutKey { get; set; }

    public int CacheSeconds { get; set; }

    public bool IsEnabled { get; set; }

    public bool IsDefault { get; set; }

    public string? SampleModelJson { get; set; }

    public List<string> DatasetKeys { get; set; } = [];

    public List<string> AllowedVariables { get; set; } = [];

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsTemplateRenderResultDto
{
    public string TemplateKey { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool UsedCache { get; set; }

    public List<string> DatasetKeys { get; set; } = [];
}

public class CmsSitePageRenderDto
{
    public string EntityType { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string RoutePath { get; set; } = string.Empty;

    public string HtmlContent { get; set; } = string.Empty;

    public string? Excerpt { get; set; }

    public string? CoverImageUrl { get; set; }

    public string? TemplateKey { get; set; }

    public bool UsedCache { get; set; }

    public DateTime? PublishedTime { get; set; }
}

public class CmsSiteRouteDto
{
    public string EntityType { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string RoutePath { get; set; } = string.Empty;

    public DateTime? LastModifiedTime { get; set; }
}

public class CmsDatasetUpsertInput
{
    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string SourceType { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int MaxResultCount { get; set; } = 20;

    public bool IsEnabled { get; set; } = true;

    public string? FiltersJson { get; set; }

    public List<string> Fields { get; set; } = [];
}

public class CmsDatasetDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string SourceType { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int MaxResultCount { get; set; }

    public bool IsEnabled { get; set; }

    public string? FiltersJson { get; set; }

    public List<string> Fields { get; set; } = [];

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsDatasetPreviewResultDto
{
    public string DatasetKey { get; set; } = string.Empty;

    public string SourceType { get; set; } = string.Empty;

    public int TotalCount { get; set; }

    public List<string> Columns { get; set; } = [];

    public List<Dictionary<string, string?>> Items { get; set; } = [];
}

public class CmsMenuItemUpsertInput
{
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int Order { get; set; }

    public bool IsEnabled { get; set; } = true;
}

public class CmsMenuItemDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int Order { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsCommentUpsertInput
{
    public Guid? MemberId { get; set; }

    public Guid? ParentId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public string Author { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Content { get; set; } = string.Empty;

    public bool IsApproved { get; set; }
}

public class CmsCommentDto : EntityDto<Guid>
{
    public Guid? MemberId { get; set; }

    public Guid? ParentId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public string Author { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Content { get; set; } = string.Empty;

    public bool IsApproved { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsRatingUpsertInput
{
    public Guid? MemberId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public int Score { get; set; }
}

public class CmsRatingDto : EntityDto<Guid>
{
    public Guid? MemberId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public int Score { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsMemberUpsertInput
{
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class CmsMemberDto : EntityDto<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastInteractionTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsSiteMemberIdentifyInput
{
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}

public class CmsSiteMemberDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}

public class CmsSiteCommentCreateInput
{
    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
}

public class CmsSiteRatingUpsertInput
{
    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int Score { get; set; }
}

public class CmsSiteCommentItemDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }
}

public class CmsSiteRatingSummaryDto
{
    public double AverageScore { get; set; }

    public int TotalCount { get; set; }
}

public class CmsSiteInteractionSummaryDto
{
    public string EntityType { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public int CommentCount { get; set; }

    public List<CmsSiteCommentItemDto> Comments { get; set; } = [];

    public CmsSiteRatingSummaryDto Rating { get; set; } = new();
}

public class CmsTagUpsertInput
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;
}

public class CmsTagDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

public class CmsMediaDescriptorUpsertInput
{
    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public long Size { get; set; }
}

public class CmsMediaDescriptorDto : EntityDto<Guid>
{
    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}
