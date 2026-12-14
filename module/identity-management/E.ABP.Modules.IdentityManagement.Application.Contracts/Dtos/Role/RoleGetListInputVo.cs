using E.ABP.Framework.Ddd;
using E.ABP.Framework.Ddd.Application.Contracts;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role
{
    public class RoleGetListInputVo : PagedAllResultRequestDto
    {
        public string? RoleName { get; set; }
        public string? RoleCode { get; set; }
        public bool? State { get; set; }


    }
}
