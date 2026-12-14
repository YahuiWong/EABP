using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SagaManagement.Domain.Models;
using E.ABP.Modules.SagaManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.SagaManagement.Application.Test;

public class SagaSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Find_And_GetLatest()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<SagaInstance>();

        var store = new SqlSugarSagaStateStore(db);
        var sagaId = Guid.NewGuid();
        var instance = new SagaInstance
        {
            SagaId = sagaId,
            OrderNumber = "SO-1",
            ProductCode = "SKU-1",
            Quantity = 1
        };
        instance.AddStep("Started", "ok");

        await store.UpsertAsync(instance);
        (await store.FindAsync(sagaId)).ShouldNotBeNull();
        (await store.GetLatestAsync(10)).Count.ShouldBeGreaterThan(0);
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-saga-store-{Guid.NewGuid():N}.db");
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
