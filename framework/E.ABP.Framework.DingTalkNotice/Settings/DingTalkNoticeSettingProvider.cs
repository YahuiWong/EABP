using E.ABP.Framework.Settings;

namespace E.ABP.Framework.DingTalkNotice.Settings;

public class DingTalkNoticeSettingProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(DingTalkNoticeSettingNames.Enabled, defaultValue: string.Empty)
                .WithGroup(DingTalkNoticeSettingNames.GroupKey, DingTalkNoticeSettingNames.GroupName, "系统级通知配置", sort: 10)
                .WithSettingType("bool")
                .WithAllowedScopes("Global")
                .WithOrder(10),

            new SettingDefinition(DingTalkNoticeSettingNames.WebhookUrl, defaultValue: string.Empty)
                .WithGroup(DingTalkNoticeSettingNames.GroupKey, DingTalkNoticeSettingNames.GroupName, "系统级通知配置", sort: 10)
                .WithSettingType("string")
                .WithAllowedScopes("Global")
                .WithOrder(20),

            new SettingDefinition(DingTalkNoticeSettingNames.Secret, defaultValue: string.Empty, isEncrypted: true)
                .WithGroup(DingTalkNoticeSettingNames.GroupKey, DingTalkNoticeSettingNames.GroupName, "系统级通知配置", sort: 10)
                .WithSettingType("password")
                .WithAllowedScopes("Global")
                .WithOrder(30),

            new SettingDefinition(DingTalkNoticeSettingNames.AtMobiles, defaultValue: string.Empty)
                .WithGroup(DingTalkNoticeSettingNames.GroupKey, DingTalkNoticeSettingNames.GroupName, "系统级通知配置", sort: 10)
                .WithSettingType("string")
                .WithAllowedScopes("Global")
                .WithOrder(40),

            new SettingDefinition(DingTalkNoticeSettingNames.AtAll, defaultValue: string.Empty)
                .WithGroup(DingTalkNoticeSettingNames.GroupKey, DingTalkNoticeSettingNames.GroupName, "系统级通知配置", sort: 10)
                .WithSettingType("bool")
                .WithAllowedScopes("Global")
                .WithOrder(50)
        );
    }
}
