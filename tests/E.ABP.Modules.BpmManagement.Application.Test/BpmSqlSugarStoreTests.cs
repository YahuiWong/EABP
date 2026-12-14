using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.BpmManagement.Domain.Models;
using E.ABP.Modules.BpmManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.BpmManagement.Application.Test;

public class BpmSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Find_Delete()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<BpmProcessDefinition>();

        var store = new SqlSugarBpmProcessDefinitionStore(db);
        await store.UpsertAsync(new BpmProcessDefinition { Id = Guid.NewGuid(), Key = "bpm.default", Name = "Default" });
        (await store.FindAsync("bpm.default")).ShouldNotBeNull();
        await store.DeleteAsync("bpm.default");
        (await store.FindAsync("bpm.default")).ShouldBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-bpm-store-{Guid.NewGuid():N}.db");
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
