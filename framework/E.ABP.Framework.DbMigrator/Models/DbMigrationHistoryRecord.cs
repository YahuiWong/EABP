using SqlSugar;

namespace E.ABP.Framework.DbMigrator.Models;

[SugarTable("eabp_db_migration_history")]
public class DbMigrationHistoryRecord
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    [SugarColumn(Length = 64)]
    public string ServiceName { get; set; } = string.Empty;

    [SugarColumn(Length = 32)]
    public string MigrationType { get; set; } = string.Empty;

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? ModuleName { get; set; }

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? Version { get; set; }

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? ScriptName { get; set; }

    [SugarColumn(Length = 128, IsNullable = true)]
    public string? ScriptHash { get; set; }

    public Guid RequestId { get; set; }

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}
