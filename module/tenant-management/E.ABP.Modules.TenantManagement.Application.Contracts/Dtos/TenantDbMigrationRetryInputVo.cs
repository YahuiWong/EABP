namespace E.ABP.Modules.TenantManagement.Application.Contracts.Dtos;

public class TenantDbMigrationRetryInputVo
{
    public Guid SyncRecordId { get; set; }

    public bool Force { get; set; }
}
