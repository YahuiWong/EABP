using Volo.Abp.Application.Services;
using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dept;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    /// <summary>
    /// Dept服务抽象
    /// </summary>
    public interface IDeptService : IEABPCrudAppService<DeptGetOutputDto, DeptGetListOutputDto, Guid, DeptGetListInputVo, DeptCreateInputVo, DeptUpdateInputVo>
    {
        Task<List<Guid>> GetChildListAsync(Guid deptId);
    }
}
