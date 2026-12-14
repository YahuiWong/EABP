using System.Reflection;
using E.ABP.Framework.SqlSugarCore;
using Shouldly;

namespace E.ABP.Framework.SqlSugarCore.Test.tests;

public class SqliteConnectionStringNormalizationTests
{
    private static readonly MethodInfo NormalizeMethod = typeof(SqlSugarDbContextFactory)
        .GetMethod("NormalizeSqliteDataSourcePath", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("NormalizeSqliteDataSourcePath method not found.");

    [Fact]
    public void Should_Normalize_Relative_DataSource_To_Absolute_Path()
    {
        var relativePath = "../../cms/E.ABP.Modules.Cms.Web/cms-dev.db";
        var input = $"DataSource={relativePath};Default Timeout=5";

        var result = InvokeNormalize(input);

        result.ShouldContain($"DataSource={Path.GetFullPath(relativePath, Directory.GetCurrentDirectory())}");
        result.ShouldContain("Default Timeout=5");
    }

    [Fact]
    public void Should_Keep_Absolute_DataSource_Unchanged()
    {
        var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), "sqlite-tests", "cms-dev.db");
        var input = $"Data Source={absolutePath};Default Timeout=5";

        var result = InvokeNormalize(input);

        result.ShouldBe(input);
    }

    [Fact]
    public void Should_Keep_InMemory_DataSource_Unchanged()
    {
        const string input = "DataSource=:memory:;Default Timeout=5";

        var result = InvokeNormalize(input);

        result.ShouldBe(input);
    }

    private static string InvokeNormalize(string connectionString)
    {
        return (string)(NormalizeMethod.Invoke(null, [connectionString])
            ?? throw new InvalidOperationException("Normalization result was null."));
    }
}
