using E.ABP.Framework.Ddd;
using E.ABP.Framework.Ddd.Application.Contracts;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.LoginLog
{
    public class LoginLogGetListInputVo : PagedAllResultRequestDto
    {
        public string? LoginUser { get; set; }

        public string? LoginIp { get; set; }
    }
}
