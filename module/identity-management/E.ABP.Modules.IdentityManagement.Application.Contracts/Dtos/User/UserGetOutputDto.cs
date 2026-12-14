using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dept;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Post;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.User
{
    public class UserGetOutputDto : EntityDto<Guid>
    {
        public string? Name { get; set; }
        public int? Age { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public string? Nick { get; set; }
        public string? Email { get; set; }
        public string? Ip { get; set; }
        public string? Address { get; set; }
        public long? Phone { get; set; }
        public string? Introduction { get; set; }
        public string? Remark { get; set; }
        public GenderEnum Sex { get; set; } = GenderEnum.Unknown;
        public bool State { get; set; }
        public DateTime CreationTime { get; set; }

        public Guid? DeptId { get; set; }

        public DeptGetOutputDto? Dept { get; set; }

        public List<PostGetListOutputDto>? Posts { get; set; }
        public List<Guid> PostIds { get; set; }

        public List<RoleGetListOutputDto>? Roles { get; set; }
        public List<Guid> RoleIds { get; set; }
    }
}
