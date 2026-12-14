using Volo.Abp.Data;

namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public class TenantRuntimeConfigSnapshot
{
    private const string ServiceConnectionSeparator = "::";

    public Guid? TenantId { get; set; }

    public string TenantName { get; set; } = ConnectionStrings.DefaultConnectionStringName;

    public long Version { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;

    public Dictionary<string, TenantRuntimeConnectionInfo> Connections { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> RuntimeOptions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public TenantRuntimeConnectionInfo GetConnectionOrDefault(string? connectionName)
    {
        return GetConnectionOrDefault(null, connectionName);
    }

    public TenantRuntimeConnectionInfo GetConnectionOrDefault(string? serviceName, string? connectionName)
    {
        var normalized = string.IsNullOrWhiteSpace(connectionName)
            ? ConnectionStrings.DefaultConnectionStringName
            : connectionName.Trim();

        var normalizedServiceName = string.IsNullOrWhiteSpace(serviceName)
            ? null
            : serviceName.Trim().ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(normalizedServiceName))
        {
            var serviceScopedName = BuildServiceScopedName(normalizedServiceName, normalized);
            if (Connections.TryGetValue(serviceScopedName, out var serviceScoped))
            {
                return serviceScoped;
            }

            var serviceDefaultName = BuildServiceScopedName(normalizedServiceName, ConnectionStrings.DefaultConnectionStringName);
            if (Connections.TryGetValue(serviceDefaultName, out var serviceDefault))
            {
                return serviceDefault;
            }
        }

        if (Connections.TryGetValue(normalized, out var named))
        {
            return named;
        }

        if (Connections.TryGetValue(ConnectionStrings.DefaultConnectionStringName, out var fallback))
        {
            return fallback;
        }

        throw new InvalidOperationException("Tenant runtime configuration does not contain a Default connection.");
    }

    private static string BuildServiceScopedName(string serviceName, string connectionName)
    {
        return $"{serviceName}{ServiceConnectionSeparator}{connectionName}";
    }
}
