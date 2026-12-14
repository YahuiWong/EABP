using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Domain.Shared.OperLog;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.OperLog
{
    public class OperationLogGetListInputVo : PagedAllResultRequestDto
    {
        public OperEnum? OperType { get; set; }
        public string? OperUser { get; set; }
    }
}
