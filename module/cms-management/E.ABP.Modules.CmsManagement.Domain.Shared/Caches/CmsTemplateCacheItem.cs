namespace E.ABP.Modules.CmsManagement.Domain.Shared.Caches;

public class CmsTemplateCacheItem
{
    public Guid Id { get; set; }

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

public class CmsTemplateCacheKey
{
    public CmsTemplateCacheKey(Guid? tenantId, string templateKey)
    {
        TenantId = tenantId;
        TemplateKey = templateKey;
    }

    public Guid? TenantId { get; set; }

    public string TemplateKey { get; set; }

    public override string ToString()
    {
        return $"CmsTemplate:{TenantId?.ToString() ?? "host"}:{TemplateKey}";
    }
}
