using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;

public class NoticeGetListOutputDto : EntityDto<Guid>
{
    public string Title { get; set; } = string.Empty;

    public NoticeTypeEnum Type { get; set; }

    public string Content { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public DateTime CreationTime { get; set; }

    public Guid? CreatorId { get; set; }

    public Guid? LastModifierId { get; set; }

    public DateTime? LastModificationTime { get; set; }

    public int OrderNum { get; set; }

    public bool State { get; set; }
}
