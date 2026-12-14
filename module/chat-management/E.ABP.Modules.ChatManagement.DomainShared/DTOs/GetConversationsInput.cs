using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class GetConversationsInput : PagedResultRequestDto
{
    /// <summary>
    /// 会话类型过滤
    /// </summary>
    public string? Type { get; set; }
}
