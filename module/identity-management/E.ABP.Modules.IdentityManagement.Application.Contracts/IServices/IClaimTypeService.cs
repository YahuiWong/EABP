using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface IClaimTypeService : IApplicationService
{
    Task<PagedResultDto<ClaimTypeGetListOutputDto>> GetListAsync([FromQuery] ClaimTypeGetListInput input);

    Task<ClaimTypeGetOutputDto> GetAsync([FromRoute] Guid id);

    Task<ClaimTypeGetOutputDto> CreateAsync([FromBody] ClaimTypeCreateInput input);

    Task<ClaimTypeGetOutputDto> UpdateAsync([FromRoute] Guid id, [FromBody] ClaimTypeUpdateInput input);

    Task DeleteAsync([FromQuery] string ids);
}
