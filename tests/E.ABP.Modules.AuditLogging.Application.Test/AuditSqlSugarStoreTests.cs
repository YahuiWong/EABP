using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.AuditLogging.Domain.Models;
using E.ABP.Modules.AuditLogging.Domain.Shared.Enums;
using E.ABP.Modules.AuditLogging.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.AuditLogging.Application.Test;

public class AuditSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Append_And_Query()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<AuditEvent>();

        var store = new SqlSugarAuditEventStore(db);
        await store.AppendAsync(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.Operation,
            Action = "save",
            UserName = "admin"
        });

        var (count, items) = await store.QueryAsync(new AuditEventQuery
        {
            EventType = AuditEventType.Operation,
            UserName = "admin"
        });

        count.ShouldBe(1);
        items[0].Action.ShouldBe("save");
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-audit-store-{Guid.NewGuid():N}.db");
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
