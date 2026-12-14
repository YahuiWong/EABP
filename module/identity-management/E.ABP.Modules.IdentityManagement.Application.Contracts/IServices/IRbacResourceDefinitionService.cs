using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Resource;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface IRbacResourceDefinitionService : IApplicationService
{
    Task<List<RbacResourceGetListOutputDto>> GetListAsync();
}
