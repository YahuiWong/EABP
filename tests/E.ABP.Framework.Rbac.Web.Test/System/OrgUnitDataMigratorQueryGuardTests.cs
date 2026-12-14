using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

/// <summary>
/// 守卫 OrgUnitDataMigrator 的查询形状，防止 SqlSugar 不可翻译表达式回归。
///
/// 背景：迁移器原先把闭包捕获的字典写进了 SqlSugar 的 Where 表达式
/// （deptToOrgUnitMap.ContainsKey(...)）。SqlSugar 无法把字典方法调用翻译成 SQL，
/// 会在运行期抛 SqlSugarException；该异常沿 InitializeSeedData → DbSeedContributorExecutor
/// 直接向上传播（无 try/catch，重试只针对 SQLite 锁），因此在全新数据库上会中断应用启动。
///
/// 之所以此前没被发现：测试用的 SQLite 是文件型且跨次运行残留，库里已有
/// sys_org_unit 数据时迁移器的 IsAnyAsync 守卫会直接跳过，测试照样全绿。
///
/// 约定：字典过滤必须留在内存中，只有可翻译的条件下推到数据库。
/// </summary>
public class OrgUnitDataMigratorQueryGuardTests
{
    private const string MigratorRelativePath =
        "module/identity-management/E.ABP.Modules.IdentityManagement.SqlSugarCore/DataSeeds/OrgUnitDataMigrator.cs";

    // 用 Concat 拼出令牌，避免本测试文件自身被扫描命中。
    private static readonly string QueryableToken = string.Concat("_", "DbQueryable");
    private static readonly string DictionaryFilterToken = string.Concat("Contains", "Key");

    [Fact]
    public void Migrator_Should_Not_Push_Dictionary_Filter_Into_SqlSugar_Queryable()
    {
        var migratorPath = Path.Combine(FindRepositoryRoot(), MigratorRelativePath.Replace('/', Path.DirectorySeparatorChar));

        File.Exists(migratorPath).ShouldBeTrue($"迁移器文件应存在：{MigratorRelativePath}");

        var source = File.ReadAllText(migratorPath);
        var queryableStatements = SplitIntoStatements(source)
            .Where(statement => statement.Contains(QueryableToken, StringComparison.Ordinal))
            .ToArray();

        queryableStatements.ShouldNotBeEmpty("迁移器应至少有一处 SqlSugar 查询。");

        var offending = queryableStatements
            .Where(statement => statement.Contains(DictionaryFilterToken, StringComparison.Ordinal))
            .ToArray();

        offending.ShouldBeEmpty(
            "SqlSugar 无法翻译闭包捕获的字典方法调用，会把异常抛到应用启动路径上。" +
            "请先把可翻译的条件下推到数据库，再在内存中做字典过滤。");
    }

    [Fact]
    public void Migrator_Should_Keep_Dictionary_Filter_In_Memory()
    {
        var migratorPath = Path.Combine(FindRepositoryRoot(), MigratorRelativePath.Replace('/', Path.DirectorySeparatorChar));

        var source = File.ReadAllText(migratorPath);

        // 防止守卫被「直接删掉过滤逻辑」的方式绕过：字典过滤仍应存在，只是不在 SQL 表达式里。
        source.Contains(DictionaryFilterToken, StringComparison.Ordinal).ShouldBeTrue(
            "迁移器应保留内存中的字典过滤，否则 Dept → OrgUnit 的映射会被悄悄去掉。");
    }

    private static IEnumerable<string> SplitIntoStatements(string source)
    {
        var statement = new List<string>();

        foreach (var rawLine in source.Split('\n'))
        {
            // 先剥掉行注释，否则解释「为什么不能这么做」的注释本身会被当成违规代码。
            var commentIndex = rawLine.IndexOf("//", StringComparison.Ordinal);
            var line = commentIndex >= 0 ? rawLine[..commentIndex] : rawLine;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            statement.Add(line);

            if (line.TrimEnd().EndsWith(';'))
            {
                yield return string.Join("\n", statement);
                statement.Clear();
            }
        }

        if (statement.Count > 0)
        {
            yield return string.Join("\n", statement);
        }
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            // 用仓库根必然存在且稳定的标志物定位。
            // 这里曾用 .para 作为标志之一，但 .para 已迁出到独立的知识库，
            // 继续依赖它会让本测试在正常检出的仓库里直接找不到根目录。
            var solutionPath = Path.Combine(current.FullName, "E.ABP.slnx");
            var modulePath = Path.Combine(current.FullName, "module");
            var testsPath = Path.Combine(current.FullName, "tests");

            if (File.Exists(solutionPath) &&
                Directory.Exists(modulePath) &&
                Directory.Exists(testsPath))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found from test base directory.");
    }
}