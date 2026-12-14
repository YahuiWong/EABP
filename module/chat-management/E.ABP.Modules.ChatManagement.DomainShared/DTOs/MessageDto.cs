using System;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class MessageDto
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderId { get; set; }

    // Note: SenderUserName and SenderDisplayName are populated in the Application layer
    // by joining with the Rbac user data

    public string Type { get; set; } = default!;

    public string Content { get; set; } = default!;

    public string? AttachmentUrl { get; set; }

    public string Status { get; set; } = default!;

    public DateTime CreationTime { get; set; }
}
