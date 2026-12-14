using E.ABP.Framework.SqlSugarCore.Abstractions;
using Shouldly;
using SqlSugar;
using Volo.Abp.Data;

namespace E.ABP.Framework.SqlSugarCore.Test.tests;

public class TenantRuntimeServiceConnectionResolutionTests
{
    [Fact]
    public void Should_Resolve_Service_Scoped_Default_Before_Global_Default()
    {
        var snapshot = new TenantRuntimeConfigSnapshot
        {
            Connections = new Dictionary<string, TenantRuntimeConnectionInfo>(StringComparer.OrdinalIgnoreCase)
            {
                ["admin::Default"] = new()
                {
                    Name = "admin::Default",
                    ConnectionString = "Data Source=admin-default.db",
                    DbType = DbType.Sqlite
                },
                [ConnectionStrings.DefaultConnectionStringName] = new()
                {
                    Name = ConnectionStrings.DefaultConnectionStringName,
                    ConnectionString = "Data Source=global-default.db",
                    DbType = DbType.Sqlite
                }
            }
        };

        var resolved = snapshot.GetConnectionOrDefault("admin", "Audit");

        resolved.Name.ShouldBe("admin::Default");
        resolved.ConnectionString.ShouldBe("Data Source=admin-default.db");
    }

    [Fact]
    public void Should_Resolve_Global_Connection_When_Service_Scope_NotFound()
    {
        var snapshot = new TenantRuntimeConfigSnapshot
        {
            Connections = new Dictionary<string, TenantRuntimeConnectionInfo>(StringComparer.OrdinalIgnoreCase)
            {
                ["Audit"] = new()
                {
                    Name = "Audit",
                    ConnectionString = "Data Source=global-audit.db",
                    DbType = DbType.Sqlite
                },
                [ConnectionStrings.DefaultConnectionStringName] = new()
                {
                    Name = ConnectionStrings.DefaultConnectionStringName,
                    ConnectionString = "Data Source=global-default.db",
                    DbType = DbType.Sqlite
                }
            }
        };

        var resolved = snapshot.GetConnectionOrDefault("cms", "Audit");

        resolved.Name.ShouldBe("Audit");
        resolved.ConnectionString.ShouldBe("Data Source=global-audit.db");
    }
}
