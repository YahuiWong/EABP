using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.NotificationManagement.Domain.Models;
using E.ABP.Modules.NotificationManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.NotificationManagement.Application.Test;

public class NotificationSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Filter_And_Mark_Read_State()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<NotificationMessage, NotificationUserState>();

        var store = new SqlSugarNotificationStore(db);
        var publishedId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await store.UpsertAsync(new NotificationMessage
        {
            Id = publishedId,
            Title = "A",
            Content = "Published",
            IsPublished = true,
            PublishedTime = DateTime.UtcNow
        });
        await store.UpsertAsync(new NotificationMessage
        {
            Id = Guid.NewGuid(),
            Title = "B",
            Content = "Draft",
            IsPublished = false
        });

        var published = await store.GetListAsync(null, true, null);
        published.Count.ShouldBe(1);
        published[0].Id.ShouldBe(publishedId);

        await store.MarkUserStateAsync(publishedId, userId, true);
        var states = await store.GetUserStatesAsync([publishedId], userId);
        states.Count.ShouldBe(1);
        states[publishedId].IsRead.ShouldBeTrue();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-notice-store-{Guid.NewGuid():N}.db");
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
