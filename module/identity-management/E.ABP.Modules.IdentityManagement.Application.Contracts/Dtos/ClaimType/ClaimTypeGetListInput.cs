using Volo.Abp.Application.Dtos;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;

public class ClaimTypeGetListInput : PagedResultRequestDto
{
    public string? Keyword { get; set; }

    public bool? State { get; set; }
}
