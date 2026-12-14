namespace E.ABP.Framework.Email.Settings;

public static class EmailSettingNames
{
    public const string GroupKey = "smtp";
    public const string GroupName = "SMTP 配置";

    public static class Smtp
    {
        public const string Host = "Email:SmtpHost";
        public const string Port = "Email:SmtpPort";
        public const string EnableSsl = "Email:EnableSsl";
        public const string FromAddress = "Email:FromAddress";
        public const string FromName = "Email:FromName";
        public const string UserName = "Email:UserName";
        public const string Password = "Email:Password";
    }
}
