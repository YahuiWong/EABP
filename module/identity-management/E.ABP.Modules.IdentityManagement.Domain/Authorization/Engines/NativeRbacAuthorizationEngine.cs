using System.Text.RegularExpressions;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Options;

namespace E.ABP.Framework.Rbac.Domain.Authorization.Engines;

public class NativeRbacAuthorizationEngine : IRbacAuthorizationEngine, ITransientDependency
{
    public string Name => RbacAuthorizationEngineNames.Native;

    public bool IsGranted(string requiredPermission, IReadOnlyCollection<string> grantedPermissions)
    {
        if (string.IsNullOrWhiteSpace(requiredPermission))
        {
            return true;
        }

        if (grantedPermissions.Count == 0)
        {
            return false;
        }

        var required = Normalize(requiredPermission);
        foreach (var item in grantedPermissions)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            var grant = Normalize(item);
            if (grant == "*" ||
                grant == UserConst.AdminPermissionCode ||
                grant == UserConst.TenantAdminPermissionCode)
            {
                return true;
            }

            if (string.Equals(required, grant, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (IsWildcardMatch(required, grant))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWildcardMatch(string requiredPermission, string grantPattern)
    {
        if (!grantPattern.Contains('*'))
        {
            return false;
        }

        var regex = "^" + Regex.Escape(grantPattern).Replace("\\*", ".*") + "$";
        return Regex.IsMatch(requiredPermission, regex, RegexOptions.IgnoreCase);
    }

    private static string Normalize(string value)
    {
        return value.Trim();
    }
}
