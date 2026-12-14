using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.Rbac.Domain.Shared.Resources;

public class ReflectionRbacResourceDefinitionDescriptorProvider : IRbacResourceDefinitionDescriptorProvider, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<RbacResourceDefinitionContributorDiscoveryOptions> _options;
    private readonly object _syncRoot = new();
    private string? _cachedOptionsFingerprint;
    private IReadOnlyList<Type>? _cachedProviderTypes;
    private IReadOnlyList<RbacResourceDefinitionDescriptor>? _cachedResources;

    public ReflectionRbacResourceDefinitionDescriptorProvider(
        IServiceProvider serviceProvider,
        IOptions<RbacResourceDefinitionContributorDiscoveryOptions> options)
    {
        _serviceProvider = serviceProvider;
        _options = options;
    }

    public IReadOnlyList<RbacResourceDefinitionDescriptor> GetResources()
    {
        var optionsFingerprint = BuildOptionsFingerprint();
        var resourcesCache = _cachedResources;
        if (resourcesCache is not null &&
            string.Equals(_cachedOptionsFingerprint, optionsFingerprint, StringComparison.Ordinal))
        {
            return CloneResources(resourcesCache);
        }

        lock (_syncRoot)
        {
            if (_cachedResources is not null &&
                string.Equals(_cachedOptionsFingerprint, optionsFingerprint, StringComparison.Ordinal))
            {
                return CloneResources(_cachedResources);
            }

            var context = new RbacResourceDefinitionContext();
            var contributors = GetOrDiscoverProviderTypes(optionsFingerprint);
            foreach (var contributorType in contributors)
            {
                var instance = ActivatorUtilities.GetServiceOrCreateInstance(_serviceProvider, contributorType);
                if (instance is IRbacResourceDefinitionProvider provider)
                {
                    provider.Define(context);
                    continue;
                }

                if (instance is IRbacResourceDefinitionContributor contributor)
                {
                    contributor.Define(context);
                }
            }

            _cachedResources = context.Build();
            _cachedOptionsFingerprint = optionsFingerprint;
            return CloneResources(_cachedResources);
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

    private static IReadOnlyList<RbacResourceDefinitionDescriptor> CloneResources(IReadOnlyList<RbacResourceDefinitionDescriptor> resources)
    {
        var cloned = new List<RbacResourceDefinitionDescriptor>(resources.Count);
        foreach (var resource in resources)
        {
            var clonedResource = new RbacResourceDefinitionDescriptor
            {
                ResourceCode = resource.ResourceCode,
                DisplayName = resource.DisplayName,
                Description = resource.Description
            };

            foreach (var action in resource.Actions)
            {
                clonedResource.Actions.Add(new RbacResourceActionDefinitionDescriptor
                {
                    ActionCode = action.ActionCode,
                    DisplayName = action.DisplayName
                });
            }

            cloned.Add(clonedResource);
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

        return typeof(IRbacResourceDefinitionProvider).IsAssignableFrom(type)
               || typeof(IRbacResourceDefinitionContributor).IsAssignableFrom(type);
    }
}
