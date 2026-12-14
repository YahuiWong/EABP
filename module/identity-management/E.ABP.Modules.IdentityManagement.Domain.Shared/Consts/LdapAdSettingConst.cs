namespace E.ABP.Framework.Rbac.Domain.Shared.Consts;

public static class LdapAdSettingConst
{
    public const string GroupKey = "directory-auth";
    public const string GroupName = "目录认证";

    public const string EnabledKey = "directory.auth.enabled";
    public const string ProviderKey = "directory.auth.provider";
    public const string ServerKey = "directory.auth.server";
    public const string PortKey = "directory.auth.port";
    public const string BaseDnKey = "directory.auth.baseDn";
    public const string SearchBaseKey = "directory.auth.searchBase";
    public const string BindDnKey = "directory.auth.bindDn";
    public const string BindPasswordKey = "directory.auth.bindPassword";
    public const string UserFilterKey = "directory.auth.userFilter";
    public const string DomainKey = "directory.auth.domain";
    public const string AutoCreateUserKey = "directory.auth.autoCreateUser";
    public const string DefaultRoleCodeKey = "directory.auth.defaultRoleCode";
}
