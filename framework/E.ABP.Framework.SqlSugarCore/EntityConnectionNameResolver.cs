using System.Reflection;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.Data;

namespace E.ABP.Framework.SqlSugarCore;

internal static class EntityConnectionNameResolver
{
    private const string ModulesSegment = ".Modules.";

    public static string? Resolve(Type entityType, DbConnOptions options)
    {
        var explicitName = entityType
            .GetCustomAttribute<ConnectionStringNameAttribute>(inherit: true)
            ?.Name;
        if (!string.IsNullOrWhiteSpace(explicitName))
        {
            return explicitName;
        }

        if (!options.EnableModuleConnectionRouting)
        {
            return null;
        }

        var entityNamespace = entityType.Namespace ?? string.Empty;
        if (TryResolveFromMap(entityNamespace, options.ModuleConnectionNameMap, out var mapped))
        {
            return mapped;
        }

        var moduleName = TryExtractModuleName(entityNamespace);
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            return null;
        }

        if (TryResolveFromMap(moduleName, options.ModuleConnectionNameMap, out mapped))
        {
            return mapped;
        }

        return moduleName;
    }

    private static bool TryResolveFromMap(
        string source,
        IReadOnlyDictionary<string, string>? map,
        out string? connectionName)
    {
        connectionName = null;
        if (string.IsNullOrWhiteSpace(source) || map is null || map.Count == 0)
        {
            return false;
        }

        if (map.TryGetValue(source, out var exact) && !string.IsNullOrWhiteSpace(exact))
        {
            connectionName = exact.Trim();
            return true;
        }

        var best = map
            .Where(x => !string.IsNullOrWhiteSpace(x.Key)
                        && !string.IsNullOrWhiteSpace(x.Value)
                        && source.StartsWith(x.Key, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Key.Length)
            .FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(best.Key) && !string.IsNullOrWhiteSpace(best.Value))
        {
            connectionName = best.Value.Trim();
            return true;
        }

        return false;
    }

    private static string? TryExtractModuleName(string? entityNamespace)
    {
        if (string.IsNullOrWhiteSpace(entityNamespace))
        {
            return null;
        }

        var markerIndex = entityNamespace.IndexOf(ModulesSegment, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            return null;
        }

        var start = markerIndex + ModulesSegment.Length;
        if (start >= entityNamespace.Length)
        {
            return null;
        }

        var remain = entityNamespace[start..];
        var end = remain.IndexOf('.');
        return (end < 0 ? remain : remain[..end]).Trim();
    }
}
