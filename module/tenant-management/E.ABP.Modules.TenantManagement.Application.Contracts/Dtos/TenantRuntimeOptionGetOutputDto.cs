namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantRuntimeOptionGetOutputDto
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string OptionGroup { get; set; } = "General";

    public string OptionKey { get; set; } = string.Empty;

    public string OptionValue { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}
