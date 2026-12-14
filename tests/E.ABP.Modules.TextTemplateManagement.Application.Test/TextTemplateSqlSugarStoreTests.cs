using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.SqlSugarCore.Stores;
using SqlSugar;
using Shouldly;

namespace E.ABP.Modules.TextTemplateManagement.Application.Test;

public class TextTemplateSqlSugarStoreTests
{
    [Fact]
    public async Task Stores_Should_Persist_And_Query()
    {
        using var db = new SqliteTestDbContext();
        db.SqlSugarClient.DbMaintenance.CreateDatabase();
        db.SqlSugarClient.CodeFirst.InitTables<TextTemplateDefinition, TextTemplateContent>();

        var definitionStore = new SqlSugarTextTemplateDefinitionStore(db);
        var contentStore = new SqlSugarTextTemplateContentStore(db);

        await definitionStore.UpsertAsync(new TextTemplateDefinition
        {
            Id = Guid.NewGuid(),
            Name = "Notice",
            DisplayName = "Notice",
            AllowedVariablesJson = "[\"Name\",\"Code\"]",
            DefaultCultureName = "en"
        });

        await contentStore.UpsertAsync(new TextTemplateContent
        {
            Id = Guid.NewGuid(),
            TemplateName = "Notice",
            CultureName = "en",
            Content = "Test"
        });

        var definition = await definitionStore.FindByNameAsync("Notice");
        definition.ShouldNotBeNull();
        definition.AllowedVariablesJson.ShouldContain("Name");
        (await contentStore.FindByTemplateAndCultureAsync("Notice", "en")).ShouldNotBeNull();
    }

    private sealed class SqliteTestDbContext : ISqlSugarDbContext, IDisposable
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-text-template-store-{Guid.NewGuid():N}.db");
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
