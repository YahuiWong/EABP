namespace E.ABP.Modules.ChatManagement.Domain.Shared.Events;

public class ChatMessageSentEto
{
    public Guid MessageId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderId { get; set; }

    public string Content { get; set; } = string.Empty;

    public List<Guid> ReceiverIds { get; set; } = new();

    public DateTime CreationTime { get; set; }
}
