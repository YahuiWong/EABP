using SqlSugar;

namespace E.ABP.Framework.DbMigrator.Models;

[SugarTable("eabp_db_seed_history")]
public class DbSeedHistoryRecord
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    [SugarColumn(Length = 64)]
    public string ServiceName { get; set; } = string.Empty;

    [SugarColumn(Length = 512)]
    public string ContributorType { get; set; } = string.Empty;

    [SugarColumn(Length = 256, IsNullable = true)]
    public string? ModuleName { get; set; }

    public Guid RequestId { get; set; }

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
}
