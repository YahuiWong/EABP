using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Modules.ChatManagement.Domain.Dtos;

namespace E.ABP.Modules.ChatManagement.Domain.Services;

public interface IChatService : IApplicationService
{
    /// <summary>
    /// 发送消息
    /// </summary>
    Task<MessageDto> SendMessageAsync(SendMessageInput input);

    /// <summary>
    /// 获取会话列表
    /// </summary>
    Task<PagedResultDto<ConversationDto>> GetConversationsAsync(GetConversationsInput input);

    /// <summary>
    /// 创建会话
    /// </summary>
    Task<ConversationDto> CreateConversationAsync(CreateConversationInput input);

    /// <summary>
    /// 获取消息历史
    /// </summary>
    Task<PagedResultDto<MessageDto>> GetMessageHistoryAsync(GetMessageHistoryInput input);

    /// <summary>
    /// 标记消息为已读
    /// </summary>
    Task MarkMessagesAsReadAsync(MarkMessagesAsReadInput input);

    /// <summary>
    /// 获取未读消息数量
    /// </summary>
    Task<int> GetUnreadMessageCountAsync(GetUnreadMessageCountInput input);

    /// <summary>
    /// 获取在线用户列表
    /// </summary>
    Task<List<OnlineUserDto>> GetOnlineUsersAsync();
}

public class OnlineUserDto
{
    public string? ConnectionId { get; set; }
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
    public Guid? TenantId { get; set; }
    public List<string> Roles { get; set; } = new();
    public DateTime LastActivityTime { get; set; }
}
