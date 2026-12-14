using E.ABP.Framework.Core.Data;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Modules.NotificationManagement.Domain.Entities;

[SugarTable("Notice")]
public class NoticeAggregateRoot : AggregateRoot<Guid>, ISoftDelete, IAuditedObject
{
    [SugarColumn(IsPrimaryKey = true)]
    public override Guid Id { get; protected set; }

    public string Title { get; set; } = string.Empty;

    public NoticeTypeEnum Type { get; set; }

    [SugarColumn(ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string Content { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTime CreationTime { get; set; }

    public Guid? CreatorId { get; set; }

    public Guid? LastModifierId { get; set; }

    public DateTime? LastModificationTime { get; set; }

    public int OrderNum { get; set; }

    public bool State { get; set; }
}
