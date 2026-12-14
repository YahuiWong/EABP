using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.WorkflowManagement.Domain.Models;
using E.ABP.Modules.WorkflowManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.WorkflowManagement.Application.Test;

public class WorkflowSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Find_Delete()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<WorkflowDefinition>();

        var store = new SqlSugarWorkflowDefinitionStore(db);
        await store.UpsertAsync(new WorkflowDefinition { Id = Guid.NewGuid(), Key = "wf.default", Name = "Default" });
        (await store.FindAsync("wf.default")).ShouldNotBeNull();
        await store.DeleteAsync("wf.default");
        (await store.FindAsync("wf.default")).ShouldBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-wf-store-{Guid.NewGuid():N}.db");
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
