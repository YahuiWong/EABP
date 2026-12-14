namespace E.ABP.Modules.SettingManagement.Domain.Shared.Events;

public class SettingChangedEto
{
    public string Version { get; set; } = string.Empty;

    public Guid? GroupId { get; set; }

    public string? SettingKey { get; set; }

    public DateTime ChangeTime { get; set; } = DateTime.UtcNow;
}
