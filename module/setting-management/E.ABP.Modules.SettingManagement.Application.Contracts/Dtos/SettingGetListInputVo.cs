using Volo.Abp.Application.Dtos;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGetListInputVo : PagedAndSortedResultRequestDto
{
    public string? SettingName { get; set; }

    public string? SettingKey { get; set; }

    public Guid? GroupId { get; set; }

    public SettingScope Scope { get; set; } = SettingScope.Global;

    public string? ScopeKey { get; set; }
}
