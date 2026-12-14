using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantGetListInputVo : PagedAndSortedResultRequestDto
{
    public string? Name { get; set; }

    public bool? IsActive { get; set; }
}
