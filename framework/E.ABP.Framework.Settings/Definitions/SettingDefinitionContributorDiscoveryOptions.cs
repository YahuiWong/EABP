using System.Reflection;

namespace E.ABP.Framework.Settings;

public class SettingDefinitionContributorDiscoveryOptions
{
    public List<Assembly> Assemblies { get; } = [];

    public List<Type> Contributors { get; } = [];

    public List<Type> DefinitionProviders { get; } = [];
}
