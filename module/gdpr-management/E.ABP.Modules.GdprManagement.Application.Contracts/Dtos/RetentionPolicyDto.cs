using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

public class RetentionPolicyDto : EntityDto<Guid>
{
    public string CategoryName { get; set; } = default!;
    public int RetentionDays { get; set; }
    public string ActionOnExpiry { get; set; } = default!;
    public bool IsActive { get; set; }
}
