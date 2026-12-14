using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role
{
    public class RoleGetOutputDto : EntityDto<Guid>
    {
        public DateTime CreationTime { get; set; } = DateTime.Now;
        public Guid? CreatorId { get; set; }
        public string? RoleName { get; set; }
        public string? RoleCode { get; set; }
        public string? Remark { get; set; }
        public DataScopeEnum DataScope { get; set; } = DataScopeEnum.ALL;
        public bool State { get; set; }

        public int OrderNum { get; set; }

        public List<Guid> DeptIds { get; set; } = new();

        public List<Guid> MenuIds { get; set; } = new();
    }
}
