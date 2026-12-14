using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using SqlSugar;

namespace E.ABP.Modules.CmsManagement.Domain.Models;

[SugarTable("cms_categories")]
public class CmsCategory
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    public int Sort { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_pages")]
public class CmsPage
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    [SugarColumn(ColumnDataType = "text")]
    public string Content { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? ContentJson { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Excerpt { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? CoverImageUrl { get; set; }

    [SugarColumn(DefaultValue = "0")]
    public CmsPublishStatus Status { get; set; } = CmsPublishStatus.Draft;

    public bool IsPublished { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? PublishedTime { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_blogs")]
public class CmsBlog
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_blog_posts")]
public class CmsBlogPost
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public Guid BlogId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    [SugarColumn(ColumnDataType = "text")]
    public string Content { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? ContentJson { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? Excerpt { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? CoverImageUrl { get; set; }

    [SugarColumn(DefaultValue = "0")]
    public CmsPublishStatus Status { get; set; } = CmsPublishStatus.Draft;

    public bool IsPublished { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? PublishedTime { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_content_tag_refs")]
public class CmsContentTagRef
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public Guid ContentId { get; set; }

    public Guid TagId { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}

[SugarTable("cms_content_media_refs")]
public class CmsContentMediaRef
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public Guid ContentId { get; set; }

    public Guid MediaId { get; set; }

    public int Sort { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}

[SugarTable("cms_templates")]
public class CmsTemplate
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string TemplateType { get; set; } = string.Empty;

    public string Engine { get; set; } = "simple-html";

    [SugarColumn(ColumnDataType = "text")]
    public string Content { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    [SugarColumn(IsNullable = true)]
    public string? LayoutKey { get; set; }

    public int CacheSeconds { get; set; } = 300;

    public bool IsEnabled { get; set; } = true;

    public bool IsDefault { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? SampleModelJson { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? DatasetKeysJson { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? AllowedVariablesJson { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_datasets")]
public class CmsDataset
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string SourceType { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Description { get; set; }

    public int MaxResultCount { get; set; } = 20;

    public bool IsEnabled { get; set; } = true;

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? FiltersJson { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = "text")]
    public string? FieldsJson { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_menu_items")]
public class CmsMenuItem
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int Order { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_members")]
public class CmsMember
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastInteractionTime { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_comments")]
public class CmsComment
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? MemberId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? ParentId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public string Author { get; set; } = string.Empty;

    [SugarColumn(IsNullable = true)]
    public string? Email { get; set; }

    public string Content { get; set; } = string.Empty;

    public bool IsApproved { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_ratings")]
public class CmsRating
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? MemberId { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public int Score { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_tags")]
public class CmsTag
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}

[SugarTable("cms_media_descriptors")]
public class CmsMediaDescriptor
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    [SugarColumn(IsNullable = true)]
    public DateTime? LastModificationTime { get; set; }
}
