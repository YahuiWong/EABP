namespace E.ABP.Modules.SettingManagement.Application.Options;

public class SettingEncryptionOptions
{
    public string Secret { get; set; } = "E.ABP.SettingManagement.DefaultSecret.ChangeInProduction";
}
