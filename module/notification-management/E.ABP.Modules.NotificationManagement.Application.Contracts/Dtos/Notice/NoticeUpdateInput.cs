using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;

public class NoticeUpdateInput
{
    public string? Title { get; set; }

    public NoticeTypeEnum? Type { get; set; }

    public string? Content { get; set; }

    public int? OrderNum { get; set; }

    public bool? State { get; set; }
}
