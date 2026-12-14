using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Settings;

namespace E.ABP.Framework.Rbac.Domain.Shared.Definitions;

public class UserPreferenceSettingProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            Build(UserPreferenceSettingConst.ThemeKey, "主题模式", "string", 10),
            Build(UserPreferenceSettingConst.InterfaceKey, "界面布局", "string", 20),
            Build(UserPreferenceSettingConst.ThemeColorKey, "主题色", "string", 30),
            Build(UserPreferenceSettingConst.TagsViewKey, "标签页开关", "bool", 40),
            Build(UserPreferenceSettingConst.SidebarLogoKey, "侧边栏 Logo", "bool", 50),
            Build(UserPreferenceSettingConst.WatermarkKey, "水印开关", "bool", 60),
            Build(UserPreferenceSettingConst.SidebarColorSchemeKey, "侧边栏配色方案", "string", 70),
            Build(UserPreferenceSettingConst.NavigationKey, "导航模式", "string", 80)
        );
    }

    private static SettingDefinition Build(string key, string displayName, string settingType, int order)
    {
        return new SettingDefinition(key, defaultValue: string.Empty, displayName: displayName, isVisibleToClients: true, isInherited: false)
            .WithGroup(UserPreferenceSettingConst.GroupKey, UserPreferenceSettingConst.GroupName, "用户级别 UI 与交互配置", sort: 30)
            .WithSettingType(settingType)
            .WithAllowedScopes("User")
            .WithOrder(order);
    }
}
