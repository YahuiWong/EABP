namespace E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;

public class SettingGroupUpdateInputVo
{
    public string GroupName { get; set; } = string.Empty;

    public string GroupKey { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int Sort { get; set; }
}
