using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Shared.Enums;
using E.ABP.Modules.OpenIddictManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.OpenIddictManagement.Application.Test;

public class OpenIddictSqlSugarStoreTests
{
    [Fact]
    public async Task Stores_Should_Persist_And_Query()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<OpenIddictClient, OpenIddictScope>();

        var clientStore = new SqlSugarOpenIddictClientStore(db);
        var scopeStore = new SqlSugarOpenIddictScopeStore(db);

        await clientStore.UpsertAsync(new OpenIddictClient
        {
            Id = Guid.NewGuid(),
            ClientId = "portal",
            ClientName = "Portal",
            ClientType = OpenIddictClientType.Public,
            AllowedScopesJson = "[\"portal.api\"]",
            AllowAuthorizationCode = true,
            AccessTokenLifetimeSeconds = 3600,
            RefreshTokenLifetimeSeconds = 604800,
            IsActive = true
        });

        await scopeStore.UpsertAsync(new OpenIddictScope
        {
            Id = Guid.NewGuid(),
            Name = "portal.api",
            DisplayName = "Portal API",
            IsEnabled = true
        });

        var client = await clientStore.FindByClientIdAsync("portal");
        client.ShouldNotBeNull();
        client.AllowedScopesJson.ShouldContain("portal.api");
        client.AccessTokenLifetimeSeconds.ShouldBe(3600);
        (await scopeStore.FindByNameAsync("portal.api")).ShouldNotBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-openiddict-store-{Guid.NewGuid():N}.db");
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
