namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class GetUnreadMessageCountInput
{
    /// <summary>
    /// 会话 ID（为空则获取所有未读消息数）
    /// </summary>
    public Guid? ConversationId { get; set; }
}
