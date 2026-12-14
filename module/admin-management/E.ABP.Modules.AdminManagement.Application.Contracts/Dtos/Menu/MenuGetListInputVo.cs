using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;

namespace E.ABP.Modules.AdminManagement.Application.Contracts.Dtos.Menu
{
    public class MenuGetListInputVo : PagedAndSortedResultRequestDto
    {

        public bool? State { get; set; }
        public string? MenuName { get; set; }
        public MenuSourceEnum MenuSource { get; set; } = MenuSourceEnum.Ruoyi;
    }
}
