using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;

public class NoticeCreateInput
{
    public string Title { get; set; } = string.Empty;

    public NoticeTypeEnum Type { get; set; }

    public string Content { get; set; } = string.Empty;

    public int OrderNum { get; set; }

    public bool State { get; set; }
}
