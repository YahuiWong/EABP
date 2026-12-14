using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantDbMigrationSyncRecordGetListInputVo : PagedAndSortedResultRequestDto
{
    public Guid? TenantId { get; set; }

    public string? ServiceName { get; set; }

    public string? Status { get; set; }
}
