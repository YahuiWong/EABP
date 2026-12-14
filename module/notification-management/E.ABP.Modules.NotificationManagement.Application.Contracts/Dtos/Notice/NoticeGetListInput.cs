using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;

namespace E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;

public class NoticeGetListInput : PagedAllResultRequestDto
{
    public string? Title { get; set; }

    public NoticeTypeEnum? Type { get; set; }
}
