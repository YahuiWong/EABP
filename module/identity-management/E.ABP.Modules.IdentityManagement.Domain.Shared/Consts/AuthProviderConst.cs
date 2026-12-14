namespace E.ABP.Framework.Rbac.Domain.Shared.Consts;

public static class AuthProviderConst
{
    public const string Email = "email";
    public const string Phone = "phone";
    public const string Wechat = "wechat";
    public const string Github = "github";

    public static readonly IReadOnlySet<string> SupportedProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Email,
        Phone,
        Wechat,
        Github
    };
}
