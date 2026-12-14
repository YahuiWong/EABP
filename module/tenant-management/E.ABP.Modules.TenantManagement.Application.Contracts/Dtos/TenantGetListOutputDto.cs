using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantGetListOutputDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public string? Description { get; set; }

    public DateTime CreationTime { get; set; }
}
