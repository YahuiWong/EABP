using Volo.Abp.Data;

namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public class TenantRuntimeConfigBuildContext
{
    public Guid? TenantId { get; }

    public string TenantName { get; }

    public IDictionary<string, TenantRuntimeConnectionInfo> Connections { get; }

    public IDictionary<string, string> RuntimeOptions { get; }

    public TenantRuntimeConfigBuildContext(
        Guid? tenantId,
        string tenantName,
        IDictionary<string, TenantRuntimeConnectionInfo> connections,
        IDictionary<string, string> runtimeOptions)
    {
        TenantId = tenantId;
        TenantName = tenantName;
        Connections = connections;
        RuntimeOptions = runtimeOptions;
    }

    public void AddOrUpdateConnection(TenantRuntimeConnectionInfo connectionInfo)
    {
        var normalizedName = string.IsNullOrWhiteSpace(connectionInfo.Name)
            ? ConnectionStrings.DefaultConnectionStringName
            : connectionInfo.Name.Trim();

        Connections[normalizedName] = new TenantRuntimeConnectionInfo
        {
            Name = normalizedName,
            ConnectionString = connectionInfo.ConnectionString,
            DbType = connectionInfo.DbType
        };
    }

    public void AddOrUpdateOption(string optionKey, string optionValue)
    {
        if (string.IsNullOrWhiteSpace(optionKey))
        {
            return;
        }

        RuntimeOptions[optionKey.Trim()] = optionValue;
    }
}
