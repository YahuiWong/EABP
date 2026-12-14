using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.FileManagement.Domain.Models;
using E.ABP.Modules.FileManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.FileManagement.Application.Test;

public class FileSqlSugarStoreTests
{
    [Fact]
    public async Task Store_Should_Add_Get_Delete_Metadata()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<FileObjectMetadata>();

        var store = new SqlSugarFileMetadataStore(db);
        var id = Guid.NewGuid();
        await store.AddAsync(new FileObjectMetadata
        {
            Id = id,
            FileName = "demo.txt",
            BlobName = "blob/demo.txt",
            ContentType = "text/plain",
            Size = 10
        });

        (await store.GetAsync(id))!.FileName.ShouldBe("demo.txt");
        await store.DeleteAsync(id);
        (await store.GetAsync(id)).ShouldBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-file-store-{Guid.NewGuid():N}.db");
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
