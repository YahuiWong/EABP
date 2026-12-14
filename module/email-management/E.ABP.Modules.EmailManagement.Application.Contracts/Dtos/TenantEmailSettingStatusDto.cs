namespace E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;

public class TenantEmailSettingStatusDto
{
    public Guid? TenantId { get; set; }

    public string GroupKey { get; set; } = string.Empty;

    public string GroupName { get; set; } = string.Empty;

    public bool IsConfigured { get; set; }

    public IReadOnlyList<string> MissingKeys { get; set; } = Array.Empty<string>();

    public IReadOnlyList<EmailSettingStatusItemDto> Items { get; set; } = Array.Empty<EmailSettingStatusItemDto>();
}

public class EmailSettingStatusItemDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsSensitive { get; set; }

    public bool IsRequired { get; set; }

    public bool HasValue { get; set; }
}
