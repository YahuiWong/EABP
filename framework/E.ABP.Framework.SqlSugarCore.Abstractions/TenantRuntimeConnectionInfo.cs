using SqlSugar;
using Volo.Abp.Data;

namespace E.ABP.Framework.SqlSugarCore.Abstractions;

public class TenantRuntimeConnectionInfo
{
    public string Name { get; set; } = ConnectionStrings.DefaultConnectionStringName;

    public string ConnectionString { get; set; } = string.Empty;

    public DbType DbType { get; set; } = DbType.Sqlite;
}
