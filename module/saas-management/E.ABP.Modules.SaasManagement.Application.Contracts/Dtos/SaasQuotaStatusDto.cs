namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class SaasQuotaStatusDto
{
    public Guid TenantId { get; set; }

    public string PlanCode { get; set; } = string.Empty;

    public int MaxUsers { get; set; }

    public int UsedUsers { get; set; }

    public bool IsUsersExceeded { get; set; }

    public int MaxStorageGb { get; set; }

    public int UsedStorageGb { get; set; }

    public bool IsStorageExceeded { get; set; }

    public long MaxApiCalls { get; set; }

    public long UsedApiCalls { get; set; }

    public bool IsApiCallsExceeded { get; set; }
}
