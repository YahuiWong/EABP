namespace E.ABP.Framework.Rbac.Domain.Shared.Options;

public class RbacAuthorizationOptions
{
    public const string SectionName = "RbacAuthorization";

    /// <summary>
    /// 可选值：Native / Casbin
    /// </summary>
    public string Engine { get; set; } = RbacAuthorizationEngineNames.Native;
}

public static class RbacAuthorizationEngineNames
{
    public const string Native = "Native";
    public const string Casbin = "Casbin";
}
