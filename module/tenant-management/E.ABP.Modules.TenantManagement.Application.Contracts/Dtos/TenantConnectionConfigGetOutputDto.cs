namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantConnectionConfigGetOutputDto
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string? ServiceName { get; set; }

    public string ConnectionName { get; set; } = string.Empty;

    public string ConnectionString { get; set; } = string.Empty;

    public string? DbType { get; set; }

    public bool IsEnabled { get; set; }

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}
