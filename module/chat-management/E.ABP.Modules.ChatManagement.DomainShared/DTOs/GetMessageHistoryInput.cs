using System;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class GetMessageHistoryInput : PagedResultRequestDto
{
    public Guid ConversationId { get; set; }

    /// <summary>
    /// 开始时间
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    public DateTime? EndTime { get; set; }
}
