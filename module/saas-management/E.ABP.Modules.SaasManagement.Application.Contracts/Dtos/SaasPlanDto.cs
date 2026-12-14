using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;

public class SaasPlanDto : EntityDto<Guid>
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public string Currency { get; set; } = "CNY";

    public string BillingCycle { get; set; } = "Monthly";

    public int MaxUsers { get; set; }

    public int MaxStorageGb { get; set; }

    public long MaxApiCalls { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime LastModificationTime { get; set; }
}
