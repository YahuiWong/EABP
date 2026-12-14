using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OperLog;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    /// <summary>
    /// OperationLog服务抽象
    /// </summary>
    public interface IOperationLogService : IEABPCrudAppService<OperationLogGetListOutputDto, Guid, OperationLogGetListInputVo>
    {

    }
}
