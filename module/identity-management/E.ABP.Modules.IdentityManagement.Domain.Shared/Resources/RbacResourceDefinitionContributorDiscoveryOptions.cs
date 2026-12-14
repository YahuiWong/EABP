using System.Reflection;

namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public class RbacResourceDefinitionContributorDiscoveryOptions
{
    public HashSet<Assembly> Assemblies { get; } = [];

    public HashSet<Type> DefinitionProviders { get; } = [];

    public HashSet<Type> Contributors { get; } = [];
}
