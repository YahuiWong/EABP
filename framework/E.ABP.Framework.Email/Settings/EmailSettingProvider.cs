using E.ABP.Framework.Settings;

namespace E.ABP.Framework.Email.Settings;

public class EmailSettingProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(EmailSettingNames.Smtp.Host, defaultValue: string.Empty)
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("string")
                .WithAllowedScopes("Tenant")
                .WithOrder(10),

            new SettingDefinition(EmailSettingNames.Smtp.Port, defaultValue: "587")
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("number")
                .WithAllowedScopes("Tenant")
                .WithOrder(20),

            new SettingDefinition(EmailSettingNames.Smtp.EnableSsl, defaultValue: "true")
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("bool")
                .WithAllowedScopes("Tenant")
                .WithOrder(30),

            new SettingDefinition(EmailSettingNames.Smtp.FromAddress, defaultValue: string.Empty)
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("string")
                .WithAllowedScopes("Tenant")
                .WithOrder(40),

            new SettingDefinition(EmailSettingNames.Smtp.FromName, defaultValue: string.Empty)
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("string")
                .WithAllowedScopes("Tenant")
                .WithOrder(50),

            new SettingDefinition(EmailSettingNames.Smtp.UserName, defaultValue: string.Empty)
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("string")
                .WithAllowedScopes("Tenant")
                .WithOrder(60),

            new SettingDefinition(EmailSettingNames.Smtp.Password, defaultValue: string.Empty, isEncrypted: true)
                .WithGroup(EmailSettingNames.GroupKey, EmailSettingNames.GroupName, "租户级邮件通知配置", sort: 20)
                .WithSettingType("password")
                .WithAllowedScopes("Tenant")
                .WithOrder(70)
        );
    }
}
