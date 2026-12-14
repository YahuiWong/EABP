using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Rbac.Domain.Authorization.Engines;

public readonly record struct RbacAuthorizationPolicy(string Subject, string Object, string Action);

public interface IRbacAuthorizationPolicyStore
{
    IReadOnlyList<RbacAuthorizationPolicy> BuildPolicies(string subject, IReadOnlyCollection<string> grantedPermissions);
}

public class PermissionCodeRbacAuthorizationPolicyStore : IRbacAuthorizationPolicyStore, ITransientDependency
{
    public IReadOnlyList<RbacAuthorizationPolicy> BuildPolicies(string subject, IReadOnlyCollection<string> grantedPermissions)
    {
        if (grantedPermissions.Count == 0)
        {
            return [];
        }

        var policies = new List<RbacAuthorizationPolicy>(grantedPermissions.Count);
        foreach (var grant in grantedPermissions)
        {
            if (string.IsNullOrWhiteSpace(grant))
            {
                continue;
            }

            var (obj, act) = ParsePermission(grant);
            policies.Add(new RbacAuthorizationPolicy(subject, obj, act));
        }

        return policies;
    }

    private static (string Obj, string Act) ParsePermission(string permission)
    {
        var normalized = permission.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized == "*")
        {
            return ("*", "*");
        }

        var sections = normalized.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (sections.Length == 0)
        {
            return ("*", "*");
        }

        if (sections.Length == 1)
        {
            return (sections[0], "*");
        }

        var action = sections[^1];
        var resource = string.Join(":", sections[..^1]);
        return (resource, string.IsNullOrWhiteSpace(action) ? "*" : action);
    }
}
