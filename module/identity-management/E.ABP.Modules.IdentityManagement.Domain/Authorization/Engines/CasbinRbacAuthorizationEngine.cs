using System.Text.RegularExpressions;
using Casbin;
using Casbin.Model;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Shared.Options;

namespace E.ABP.Framework.Rbac.Domain.Authorization.Engines;

public class CasbinRbacAuthorizationEngine : IRbacAuthorizationEngine, ITransientDependency
{
    private const string CurrentSubject = "current";
    private readonly IRbacAuthorizationPolicyStore _policyStore;

    private const string CasbinModelText = """
                                           [request_definition]
                                           r = sub, obj, act

                                           [policy_definition]
                                           p = sub, obj, act

                                           [policy_effect]
                                           e = some(where (p.eft == allow))

                                           [matchers]
                                           m = r.sub == p.sub && regexMatch(r.obj, p.obj) && regexMatch(r.act, p.act)
                                           """;

    public string Name => RbacAuthorizationEngineNames.Casbin;

    public CasbinRbacAuthorizationEngine(IRbacAuthorizationPolicyStore policyStore)
    {
        _policyStore = policyStore;
    }

    // Keep a parameterless constructor for direct unit testing.
    public CasbinRbacAuthorizationEngine()
        : this(new PermissionCodeRbacAuthorizationPolicyStore())
    {
    }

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

        var (requiredObj, requiredAct) = ParsePermission(requiredPermission);

        var model = DefaultModel.CreateFromText(CasbinModelText);
        var enforcer = new Enforcer(model, null, null);

        var policies = _policyStore.BuildPolicies(CurrentSubject, grantedPermissions);
        foreach (var policy in policies)
        {
            enforcer.AddPolicy(policy.Subject, ToRegexPattern(policy.Object), ToRegexPattern(policy.Action));
        }

        return enforcer.Enforce([CurrentSubject, requiredObj, requiredAct]);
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

        var act = sections[^1];
        var obj = string.Join(":", sections[..^1]);
        return (obj, string.IsNullOrWhiteSpace(act) ? "*" : act);
    }

    private static string ToRegexPattern(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value == "*")
        {
            return "^.*$";
        }

        var regex = "^" + Regex.Escape(value.Trim()).Replace("\\*", ".*") + "$";
        return regex;
    }
}
