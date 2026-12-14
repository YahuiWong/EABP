namespace E.ABP.Framework.Settings;

public class SettingGroupDefinitionBuilder
{
    private readonly SettingDefinitionContext _context;
    private readonly SettingGroupDefinitionDescriptor _group;

    internal SettingGroupDefinitionBuilder(SettingDefinitionContext context, SettingGroupDefinitionDescriptor group)
    {
        _context = context;
        _group = group;
    }

    public SettingGroupDefinitionBuilder AddSetting(SettingDefinitionDescriptor setting)
    {
        _context.AddSetting(_group, setting);
        return this;
    }
}
