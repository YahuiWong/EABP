using System.Collections.Generic;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class CreateConversationInput
{
    /// <summary>
    /// 会话类型 (Private/Group)
    /// </summary>
    public string Type { get; set; } = "Private";

    /// <summary>
    /// 会话名称
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// 会话描述
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 会话成员ID列表
    /// </summary>
    public List<Guid> Members { get; set; } = new();
}
