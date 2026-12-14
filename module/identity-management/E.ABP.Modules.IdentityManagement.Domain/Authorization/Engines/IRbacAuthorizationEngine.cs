namespace E.ABP.Framework.Rbac.Domain.Authorization.Engines;

public interface IRbacAuthorizationEngine
{
    string Name { get; }

    bool IsGranted(string requiredPermission, IReadOnlyCollection<string> grantedPermissions);
}

public interface IRbacAuthorizationEngineResolver
{
    IRbacAuthorizationEngine Resolve();
}
