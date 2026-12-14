using SqlSugar;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.ChatManagement.Domain.Entities;

[SugarTable("chat_message")]
public class Message : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    /// <summary>
    /// 会话 ID
    /// </summary>
    public Guid ConversationId { get; protected set; }

    /// <summary>
    /// 发送者 ID
    /// </summary>
    public Guid SenderId { get; protected set; }

    /// <summary>
    /// 消息类型：Text(文本)、Image(图片)、File(文件)
    /// </summary>
    public string Type { get; protected set; } = default!;

    /// <summary>
    /// 消息内容（文本消息为内容，其他类型为 JSON）
    /// </summary>
    public string Content { get; protected set; } = default!;

    /// <summary>
    /// 附件 URL（图片、文件等）
    /// </summary>
    public string? AttachmentUrl { get; protected set; }

    /// <summary>
    /// 消息状态：Sent(已发送)、Delivered(已送达)、Read(已读)
    /// </summary>
    public string Status { get; set; } = "Sent";

    /// <summary>
    /// 发送时间
    /// </summary>
    public DateTime CreationTime { get; set; }

    /// <summary>
    /// 创建者 ID（发送者）
    /// </summary>
    public Guid? CreatorId { get; set; }

    // 默认构造函数（供 ORM 使用）
    public Message()
    {
    }

    protected Message(Guid id, Guid? tenantId, Guid conversationId, Guid senderId, string type, string content)
    {
        Id = id;
        TenantId = tenantId;
        ConversationId = conversationId;
        SenderId = senderId;
        Type = type;
        Content = content;
        CreationTime = DateTime.UtcNow;
    }

    public static Message CreateTextMessage(Guid id, Guid tenantId, Guid conversationId, Guid senderId, string content)
    {
        return new Message
        {
            Id = id,
            TenantId = tenantId,
            ConversationId = conversationId,
            SenderId = senderId,
            Type = "Text",
            Content = content,
            CreationTime = DateTime.UtcNow
        };
    }

    public static Message CreateMediaMessage(Guid id, Guid tenantId, Guid conversationId, Guid senderId, string type, string content, string attachmentUrl)
    {
        return new Message
        {
            Id = id,
            TenantId = tenantId,
            ConversationId = conversationId,
            SenderId = senderId,
            Type = type,
            Content = content,
            AttachmentUrl = attachmentUrl,
            CreationTime = DateTime.UtcNow
        };
    }
}
