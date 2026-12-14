using System;
using System.Collections.Generic;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class MarkMessagesAsReadInput
{
    public Guid ConversationId { get; set; }

    /// <summary>
    /// 消息 ID 列表（为空则标记会话所有消息为已读）
    /// </summary>
    public List<Guid> MessageIds { get; set; } = new();
}
