using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Settings;

public class ReflectionSettingDefinitionDescriptorProvider : ISettingDefinitionDescriptorProvider, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<SettingDefinitionContributorDiscoveryOptions> _options;
    private readonly object _syncRoot = new();
    private string? _cachedOptionsFingerprint;
    private IReadOnlyList<Type>? _cachedProviderTypes;
    private IReadOnlyList<SettingGroupDefinitionDescriptor>? _cachedGroups;

    public ReflectionSettingDefinitionDescriptorProvider(
        IServiceProvider serviceProvider,
        IOptions<SettingDefinitionContributorDiscoveryOptions> options)
    {
        _serviceProvider = serviceProvider;
        _options = options;
    }

    public IReadOnlyList<SettingGroupDefinitionDescriptor> GetGroups()
    {
        var optionsFingerprint = BuildOptionsFingerprint();
        var groupsCache = _cachedGroups;
        if (groupsCache is not null && string.Equals(_cachedOptionsFingerprint, optionsFingerprint, StringComparison.Ordinal))
        {
            return CloneGroups(groupsCache);
        }

        lock (_syncRoot)
        {
            if (_cachedGroups is not null &&
                string.Equals(_cachedOptionsFingerprint, optionsFingerprint, StringComparison.Ordinal))
            {
                return CloneGroups(_cachedGroups);
            }

            var context = new SettingDefinitionContext();
            var contributors = GetOrDiscoverProviderTypes(optionsFingerprint);

            foreach (var contributorType in contributors)
            {
                var instance = ActivatorUtilities.GetServiceOrCreateInstance(_serviceProvider, contributorType);
                if (instance is ISettingDefinitionProvider settingDefinitionProvider)
                {
                    settingDefinitionProvider.Define(context);
                    continue;
                }

                if (instance is ISettingDefinitionContributor contributor)
                {
                    contributor.Define(context);
                }
            }

            _cachedGroups = context.Build();
            _cachedOptionsFingerprint = optionsFingerprint;
            return CloneGroups(_cachedGroups);
        }
    }

    private IReadOnlyList<Type> GetOrDiscoverProviderTypes(string optionsFingerprint)
    {
        if (_cachedProviderTypes is not null &&
            string.Equals(_cachedOptionsFingerprint, optionsFingerprint, StringComparison.Ordinal))
        {
            return _cachedProviderTypes;
        }

        _cachedProviderTypes = DiscoverProviderTypes();
        return _cachedProviderTypes;
    }

    private string BuildOptionsFingerprint()
    {
        var option = _options.Value;
        var assemblyParts = option.Assemblies
            .Where(x => x is not null)
            .Select(x => x.FullName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        var providerParts = option.DefinitionProviders
            .Concat(option.Contributors)
            .Where(x => x is not null)
            .Select(x => x.FullName)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        return $"{string.Join('|', assemblyParts)}::{string.Join('|', providerParts)}";
    }

    private static IReadOnlyList<SettingGroupDefinitionDescriptor> CloneGroups(IReadOnlyList<SettingGroupDefinitionDescriptor> groups)
    {
        var cloned = new List<SettingGroupDefinitionDescriptor>(groups.Count);
        foreach (var group in groups)
        {
            var cloneGroup = new SettingGroupDefinitionDescriptor
            {
                GroupKey = group.GroupKey,
                GroupName = group.GroupName,
                Description = group.Description,
                Sort = group.Sort
            };

            foreach (var setting in group.Settings)
            {
                cloneGroup.Settings.Add(new SettingDefinitionDescriptor
                {
                    SettingKey = setting.SettingKey,
                    SettingName = setting.SettingName,
                    DisplayName = setting.DisplayName,
                    Description = setting.Description,
                    SettingType = setting.SettingType,
                    SeedValue = setting.SeedValue,
                    DefaultValue = setting.DefaultValue,
                    IsInherited = setting.IsInherited,
                    IsVisibleToClients = setting.IsVisibleToClients,
                    AllowedScopes = setting.AllowedScopes,
                    OrderNum = setting.OrderNum,
                    IsSensitive = setting.IsSensitive
                });
            }

            cloned.Add(cloneGroup);
        }

        return cloned;
    }

    private IReadOnlyList<Type> DiscoverProviderTypes()
    {
        var explicitTypes = _options.Value.DefinitionProviders
            .Concat(_options.Value.Contributors)
            .Where(IsValidDefinitionType)
            .Distinct()
            .OrderBy(x => x.FullName, StringComparer.Ordinal)
            .ToList();

        if (explicitTypes.Count > 0)
        {
            return explicitTypes;
        }

        var result = new HashSet<Type>();
        var assemblies = new HashSet<Assembly>(_options.Value.Assemblies);
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            var assemblyName = assembly.GetName().Name;
            if (string.IsNullOrWhiteSpace(assemblyName))
            {
                continue;
            }

            if (assemblyName.StartsWith("E.ABP.", StringComparison.OrdinalIgnoreCase))
            {
                assemblies.Add(assembly);
            }
        }

        foreach (var assembly in assemblies)
        {
            foreach (var type in GetLoadableTypes(assembly))
            {
                if (IsValidDefinitionType(type))
                {
                    result.Add(type);
                }
            }
        }

        return result.OrderBy(x => x.FullName, StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(x => x is not null).Cast<Type>();
        }
    }

    private static bool IsValidDefinitionType(Type type)
    {
        if (type is not { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
        {
            return false;
        }

        return typeof(ISettingDefinitionProvider).IsAssignableFrom(type)
               || typeof(ISettingDefinitionContributor).IsAssignableFrom(type);
    }
}
