using System;
using System.Collections.Generic;

namespace E.ABP.Modules.ChatManagement.Domain.Dtos;

public class ConversationDto
{
    public Guid Id { get; set; }

    public string Type { get; set; } = default!;

    public string Name { get; set; } = default!;

    public string? Description { get; set; }

    public DateTime? LastMessageTime { get; set; }

    public string? LastMessageContent { get; set; }

    // Note: Members are stored as JSON in the database
    // and populated in the Application layer

    public int UnreadCount { get; set; }

    public DateTime CreationTime { get; set; }
}
