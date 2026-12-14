using SqlSugar;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Notifications;

namespace E.ABP.Modules.NotificationManagement.Domain.Models;

[SugarTable("sys_notification_message")]
public class NotificationMessage
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Type { get; set; } = "System";

    public bool IsPublished { get; set; }

    public string TargetScope { get; set; } = NotificationTargetScope.All;

    [SugarColumn(IsNullable = true, ColumnDataType = SqlSugar.StaticConfig.CodeFirst_BigString)]
    public string? TargetUserIds { get; set; }

    [SugarColumn(IsNullable = true, ColumnDataType = SqlSugar.StaticConfig.CodeFirst_BigString)]
    public string? TargetRoleNames { get; set; }

    [SugarColumn(IsNullable = true)]
    public Guid? TenantId { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? PublishedTime { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
