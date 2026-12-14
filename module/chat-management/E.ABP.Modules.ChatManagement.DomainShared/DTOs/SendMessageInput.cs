using System;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class SendMessageInput
{
    public Guid ConversationId { get; set; }

    public string Type { get; set; } = "Text";

    public string Content { get; set; } = default!;

    public string? AttachmentUrl { get; set; }
}
