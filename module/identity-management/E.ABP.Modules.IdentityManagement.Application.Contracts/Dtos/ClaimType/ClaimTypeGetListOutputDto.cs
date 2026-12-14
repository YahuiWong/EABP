using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;

public class ClaimTypeGetListOutputDto : EntityDto<Guid>
{
    public string ClaimType { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsRequired { get; set; }

    public bool State { get; set; }

    public int OrderNum { get; set; }

    public DateTime CreationTime { get; set; }

    public Guid? CreatorId { get; set; }
}
