using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Settings;

namespace E.ABP.Framework.Rbac.Domain.Shared.Definitions;

public class LdapAdSettingProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            Build(LdapAdSettingConst.EnabledKey, "启用目录认证", "bool", "false", 10),
            Build(LdapAdSettingConst.ProviderKey, "目录类型", "string", "ldap", 20),
            Build(LdapAdSettingConst.ServerKey, "服务器地址", "string", string.Empty, 30),
            Build(LdapAdSettingConst.PortKey, "端口", "int", "389", 40),
            Build(LdapAdSettingConst.BaseDnKey, "Base DN", "string", string.Empty, 50),
            Build(LdapAdSettingConst.SearchBaseKey, "搜索根 DN", "string", string.Empty, 60),
            Build(LdapAdSettingConst.BindDnKey, "绑定账号 DN", "string", string.Empty, 70),
            BuildSensitive(LdapAdSettingConst.BindPasswordKey, "绑定密码", "string", 80),
            Build(LdapAdSettingConst.UserFilterKey, "用户过滤器", "string", "(uid={0})", 90),
            Build(LdapAdSettingConst.DomainKey, "域标识", "string", string.Empty, 100),
            Build(LdapAdSettingConst.AutoCreateUserKey, "自动创建本地用户", "bool", "true", 110),
            Build(LdapAdSettingConst.DefaultRoleCodeKey, "默认角色编码", "string", string.Empty, 120)
        );
    }

    private static SettingDefinition Build(
        string key,
        string displayName,
        string settingType,
        string defaultValue,
        int order)
    {
        return new SettingDefinition(key, defaultValue: defaultValue, displayName: displayName, isVisibleToClients: false, isInherited: true)
            .WithGroup(LdapAdSettingConst.GroupKey, LdapAdSettingConst.GroupName, "LDAP/AD 企业目录认证配置", sort: 40)
            .WithSettingType(settingType)
            .WithAllowedScopes("Global")
            .WithOrder(order);
    }

    private static SettingDefinition BuildSensitive(
        string key,
        string displayName,
        string settingType,
        int order)
    {
        return new SettingDefinition(key, defaultValue: string.Empty, displayName: displayName, isVisibleToClients: false, isInherited: true, isEncrypted: true)
            .WithGroup(LdapAdSettingConst.GroupKey, LdapAdSettingConst.GroupName, "LDAP/AD 企业目录认证配置", sort: 40)
            .WithSettingType(settingType)
            .WithAllowedScopes("Global")
            .WithOrder(order);
    }
}
