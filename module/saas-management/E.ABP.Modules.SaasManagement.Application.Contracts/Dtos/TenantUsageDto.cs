namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class TenantUsageDto
{
    public Guid TenantId { get; set; }

    public int UsedUsers { get; set; }

    public int UsedStorageGb { get; set; }

    public long UsedApiCalls { get; set; }

    public DateTime LastReportTime { get; set; }
}
