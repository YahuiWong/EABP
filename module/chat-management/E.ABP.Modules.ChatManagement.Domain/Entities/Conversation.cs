using SqlSugar;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.ChatManagement.Domain.Entities;

[SugarTable("chat_conversation")]
public class Conversation : AggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    /// <summary>
    /// 会话类型：Private(私聊) 或 Group(群聊)
    /// </summary>
    public string Type { get; protected set; } = default!;

    /// <summary>
    /// 会话名称（私聊为对方用户名，群聊为群名）
    /// </summary>
    public string Name { get; protected set; } = default!;

    /// <summary>
    /// 会话描述
    /// </summary>
    public string? Description { get; protected set; }

    /// <summary>
    /// 最后消息时间
    /// </summary>
    public DateTime? LastMessageTime { get; set; }

    /// <summary>
    /// 最后消息内容
    /// </summary>
    public string? LastMessageContent { get; set; }

    /// <summary>
    /// 会话成员（JSON 存储用户 ID 列表）
    /// </summary>
    public string Members { get; protected set; } = default!;

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreationTime { get; set; }

    /// <summary>
    /// 创建者 ID
    /// </summary>
    public Guid? CreatorId { get; set; }

    // 默认构造函数（供 ORM 使用）
    public Conversation()
    {
    }

    protected Conversation(Guid id, Guid? tenantId, string type, string name, string memberIdsJson)
    {
        Id = id;
        TenantId = tenantId;
        Type = type;
        Name = name;
        Members = memberIdsJson;
        CreationTime = DateTime.UtcNow;
    }

    public static Conversation CreatePrivateConversation(Guid id, Guid tenantId, string name, string memberIdsJson)
    {
        return new Conversation
        {
            Id = id,
            TenantId = tenantId,
            Type = "Private",
            Name = name,
            Members = memberIdsJson,
            CreationTime = DateTime.UtcNow
        };
    }

    public static Conversation CreateGroupConversation(Guid id, Guid tenantId, string name, string description, string memberIdsJson)
    {
        return new Conversation
        {
            Id = id,
            TenantId = tenantId,
            Type = "Group",
            Name = name,
            Description = description,
            Members = memberIdsJson,
            CreationTime = DateTime.UtcNow
        };
    }
}
