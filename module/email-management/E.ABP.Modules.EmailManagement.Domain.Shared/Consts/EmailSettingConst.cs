using E.ABP.Framework.Email.Settings;

namespace E.ABP.Modules.EmailManagement.Domain.Shared.Consts;

public static class EmailSettingConst
{
    public const string GroupKey = EmailSettingNames.GroupKey;
    public const string GroupName = EmailSettingNames.GroupName;

    public const string SmtpHostKey = EmailSettingNames.Smtp.Host;
    public const string SmtpPortKey = EmailSettingNames.Smtp.Port;
    public const string EnableSslKey = EmailSettingNames.Smtp.EnableSsl;
    public const string FromAddressKey = EmailSettingNames.Smtp.FromAddress;
    public const string FromNameKey = EmailSettingNames.Smtp.FromName;
    public const string UserNameKey = EmailSettingNames.Smtp.UserName;
    public const string PasswordKey = EmailSettingNames.Smtp.Password;

    public static readonly IReadOnlyList<EmailSettingDefinition> RequiredSettings =
    [
        new EmailSettingDefinition(SmtpHostKey, "SMTP服务器", "string", string.Empty, false, true),
        new EmailSettingDefinition(SmtpPortKey, "SMTP端口", "number", "587", false, true),
        new EmailSettingDefinition(EnableSslKey, "启用SSL", "bool", "true", false, true),
        new EmailSettingDefinition(FromAddressKey, "发件邮箱", "string", string.Empty, false, true),
        new EmailSettingDefinition(FromNameKey, "发件人名称", "string", "EABP", false, true),
        new EmailSettingDefinition(UserNameKey, "SMTP账号", "string", string.Empty, false, true),
        new EmailSettingDefinition(PasswordKey, "SMTP密码", "password", string.Empty, true, true)
    ];
}

public sealed record EmailSettingDefinition(
    string Key,
    string Name,
    string Type,
    string DefaultValue,
    bool IsSensitive,
    bool IsRequired);
