using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.LanguageManagement.Domain.Models;
using E.ABP.Modules.LanguageManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.LanguageManagement.Application.Test;

public class LanguageSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Upsert_Find_Delete()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<LanguageTextEntry>();

        var store = new SqlSugarLanguageTextStore(db);
        await store.UpsertAsync(new LanguageTextEntry
        {
            Id = Guid.NewGuid(),
            Resource = "Portal",
            Culture = "en",
            Key = "title",
            Value = "Portal"
        });

        (await store.FindAsync("Portal", "en", "title"))!.Value.ShouldBe("Portal");
        await store.DeleteAsync("Portal", "en", "title");
        (await store.FindAsync("Portal", "en", "title")).ShouldBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-lang-store-{Guid.NewGuid():N}.db");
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
