using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.ReportManagement.Domain.Models;
using E.ABP.Modules.ReportManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.ReportManagement.Application.Test;

public class ReportSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Find_Delete()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<ReportDefinition>();

        var store = new SqlSugarReportDefinitionStore(db);
        await store.UpsertAsync(new ReportDefinition { Id = Guid.NewGuid(), Key = "report.default", Name = "Default" });
        (await store.FindAsync("report.default")).ShouldNotBeNull();
        await store.DeleteAsync("report.default");
        (await store.FindAsync("report.default")).ShouldBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-report-store-{Guid.NewGuid():N}.db");
        public ISqlSugarClient SqlSugarClient { get; }

        public SqliteTestDbContext()
        {
            SqlSugarClient = new SqlSugarScope(new ConnectionConfig
            {
                DbType = DbType.Sqlite,
                ConnectionString = $"DataSource={_dbPath}",
                IsAutoCloseConnection = true,
                InitKeyType = InitKeyType.Attribute
            });
        }

        public ISqlSugarClient GetConnectionClient(string? connectionName = null) => SqlSugarClient;
        public void BackupDataBase() { }

        public void Dispose()
        {
            try
            {
                if (File.Exists(_dbPath))
                {
                    File.Delete(_dbPath);
                }
            }
            catch
            {
                // ignore file cleanup failures in tests
            }
        }
    }
}
