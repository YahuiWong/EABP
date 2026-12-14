using SqlSugar;

namespace E.ABP.Modules.NotificationManagement.Domain.Models;

[SugarTable("sys_notification_user_state")]
public class NotificationUserState
{
    [SugarColumn(IsPrimaryKey = true)]
    public Guid Id { get; set; }

    public Guid NotificationId { get; set; }

    public Guid UserId { get; set; }

    public bool IsRead { get; set; }

    [SugarColumn(IsNullable = true)]
    public DateTime? ReadTime { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;

    public DateTime LastModificationTime { get; set; } = DateTime.UtcNow;
}
