namespace E.ABP.Framework.Settings;

public interface ISettingDefinitionDescriptorProvider
{
    IReadOnlyList<SettingGroupDefinitionDescriptor> GetGroups();
}
