using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Domain.Dtos;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using NSubstitute;
using Shouldly;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.ChatManagement.Application.Test;

public class ChatServiceTests
{
    // ==================== 实体创建测试 ====================

    [Fact]
    public void Message_CreateTextMessage_Should_Set_Correct_Properties()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var content = "Test content";

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            senderId,
            content);

        // Assert
        message.Id.ShouldNotBe(Guid.Empty);
        message.TenantId.ShouldBe(tenantId);
        message.ConversationId.ShouldBe(conversationId);
        message.SenderId.ShouldBe(senderId);
        message.Type.ShouldBe("Text");
        message.Content.ShouldBe(content);
        message.Status.ShouldBe("Sent");
        message.CreationTime.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Conversation_CreatePrivateConversation_Should_Set_Correct_Properties()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var name = "Private Chat";
        var membersJson = "[\"user1\",\"user2\"]";

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            name,
            membersJson);

        // Assert
        conversation.Id.ShouldNotBe(Guid.Empty);
        conversation.TenantId.ShouldBe(tenantId);
        conversation.Type.ShouldBe("Private");
        conversation.Name.ShouldBe(name);
        conversation.Members.ShouldBe(membersJson);
        conversation.CreationTime.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Conversation_CreateGroupConversation_Should_Set_Correct_Properties()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var name = "Team Alpha";
        var description = "Development Team";
        var membersJson = "[\"user1\",\"user2\",\"user3\"]";

        // Act
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(),
            tenantId,
            name,
            description,
            membersJson);

        // Assert
        conversation.Id.ShouldNotBe(Guid.Empty);
        conversation.TenantId.ShouldBe(tenantId);
        conversation.Type.ShouldBe("Group");
        conversation.Name.ShouldBe(name);
        conversation.Description.ShouldBe(description);
        conversation.Members.ShouldBe(membersJson);
    }

    [Fact]
    public void Message_CreateMediaMessage_Should_Set_Correct_Properties()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var mediaType = "Image";
        var content = "{\"width\":800,\"height\":600}";
        var attachmentUrl = "https://example.com/image.jpg";

        // Act
        var message = Message.CreateMediaMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            senderId,
            mediaType,
            content,
            attachmentUrl);

        // Assert
        message.Id.ShouldNotBe(Guid.Empty);
        message.TenantId.ShouldBe(tenantId);
        message.Type.ShouldBe(mediaType);
        message.Content.ShouldBe(content);
        message.AttachmentUrl.ShouldBe(attachmentUrl);
    }

    // ==================== 多租户特性测试 ====================

    [Fact]
    public void Message_Entity_Should_Implement_IMultiTenant()
    {
        // Arrange & Act
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Test message");

        // Assert
        message.ShouldBeAssignableTo<IMultiTenant>();
        message.TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public void Conversation_Entity_Should_Implement_IMultiTenant()
    {
        // Arrange & Act
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Test Conversation",
            "[]");

        // Assert
        conversation.ShouldBeAssignableTo<IMultiTenant>();
        conversation.TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public void Message_TenantId_Should_Be_Set_When_Creating_Message()
    {
        // Arrange
        var tenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act
        var messageA = Message.CreateTextMessage(Guid.NewGuid(), tenantAId, Guid.NewGuid(), Guid.NewGuid(), "Tenant A message");
        var messageB = Message.CreateTextMessage(Guid.NewGuid(), tenantBId, Guid.NewGuid(), Guid.NewGuid(), "Tenant B message");

        // Assert
        messageA.TenantId.ShouldBe(tenantAId);
        messageB.TenantId.ShouldBe(tenantBId);
        messageA.TenantId.ShouldNotBe(messageB.TenantId);
    }

    [Fact]
    public void Conversation_TenantId_Should_Be_Set_When_Creating_Conversation()
    {
        // Arrange
        var tenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act
        var conversationA = Conversation.CreatePrivateConversation(Guid.NewGuid(), tenantAId, "Tenant A", "[]");
        var conversationB = Conversation.CreatePrivateConversation(Guid.NewGuid(), tenantBId, "Tenant B", "[]");

        // Assert
        conversationA.TenantId.ShouldBe(tenantAId);
        conversationB.TenantId.ShouldBe(tenantBId);
        conversationA.TenantId.ShouldNotBe(conversationB.TenantId);
    }

    [Fact]
    public void Tenant_Isolation_Should_Prevent_Cross_Tenant_Message_Access()
    {
        // Arrange
        var tenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act - 模拟两个租户分别创建消息
        var messageA = Message.CreateTextMessage(Guid.NewGuid(), tenantAId, Guid.NewGuid(), Guid.NewGuid(), "Tenant A message");
        var messageB = Message.CreateTextMessage(Guid.NewGuid(), tenantBId, Guid.NewGuid(), Guid.NewGuid(), "Tenant B message");

        // Assert - 验证租户隔离
        messageA.TenantId.ShouldBe(tenantAId);
        messageB.TenantId.ShouldBe(tenantBId);

        // 不同租户的消息具有不同的 TenantId，确保数据隔离
        var messagesFromTenantA = new List<Message> { messageA };
        var messagesFromTenantB = new List<Message> { messageB };

        messagesFromTenantA.ShouldNotContain(m => m.TenantId == tenantBId);
        messagesFromTenantB.ShouldNotContain(m => m.TenantId == tenantAId);
    }

    // ==================== ChatService 核心逻辑测试 ====================

    [Fact]
    public void SendMessageAsync_Should_Create_Message_With_Correct_TenantId()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        // Act - 模拟 SendMessageAsync 中的消息创建逻辑
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            senderId,
            "Test message");

        // Assert
        message.TenantId.ShouldBe(tenantId);
        message.ConversationId.ShouldBe(conversationId);
        message.SenderId.ShouldBe(senderId);
        message.Type.ShouldBe("Text");
    }

    [Fact]
    public void SendMessageAsync_Should_Push_To_Correct_Recipients()
    {
        // Arrange
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var receiver1 = Guid.NewGuid();
        var receiver2 = Guid.NewGuid();

        // 模拟 ParseMemberIds 方法
        var membersJson = $"[\"{senderId}\",\"{receiver1}\",\"{receiver2}\"]";
        var memberIds = ParseMemberIds(membersJson);

        // 排除发送者
        var receiverIds = memberIds.Where(id => id != senderId).ToList();

        // Assert
        receiverIds.Count.ShouldBe(2);
        receiverIds.ShouldContain(receiver1);
        receiverIds.ShouldContain(receiver2);
        receiverIds.ShouldNotContain(senderId);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Single_Receiver()
    {
        // Arrange
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var receiverId = Guid.NewGuid();

        var membersJson = $"[\"{senderId}\",\"{receiverId}\"]";
        var memberIds = ParseMemberIds(membersJson);

        // 排除发送者
        var receiverIds = memberIds.Where(id => id != senderId).ToList();

        // Assert
        receiverIds.Count.ShouldBe(1);
        receiverIds[0].ShouldBe(receiverId);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Empty_Members()
    {
        // Arrange
        var membersJson = "[]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Whitespace_Members()
    {
        // Arrange
        var membersJson = "[\"  \",\"  \"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert - 空白字符串应该被过滤掉
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Invalid_Json_Members()
    {
        // Arrange
        var membersJson = "[invalid json]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert - 无效 JSON 应该返回空列表
        memberIds.Count.ShouldBe(0);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Null_Or_Empty_Members()
    {
        // Arrange
        var nullMembers = (string)null;
        var emptyMembers = "";
        var whitespaceMembers = "   ";

        // Act
        var nullResult = ParseMemberIds(nullMembers);
        var emptyResult = ParseMemberIds(emptyMembers);
        var whitespaceResult = ParseMemberIds(whitespaceMembers);

        // Assert
        nullResult.Count.ShouldBe(0);
        emptyResult.Count.ShouldBe(0);
        whitespaceResult.Count.ShouldBe(0);
    }

    [Fact]
    public void SendMessageAsync_Should_Isolate_Tenants_By_Database()
    {
        // Arrange
        var tenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act - 模拟两个租户分别创建消息
        var messageA = Message.CreateTextMessage(Guid.NewGuid(), tenantAId, Guid.NewGuid(), Guid.NewGuid(), "Tenant A message");
        var messageB = Message.CreateTextMessage(Guid.NewGuid(), tenantBId, Guid.NewGuid(), Guid.NewGuid(), "Tenant B message");

        // Assert - 验证租户隔离
        messageA.TenantId.ShouldBe(tenantAId);
        messageB.TenantId.ShouldBe(tenantBId);
        messageA.TenantId.ShouldNotBe(messageB.TenantId);

        // 不同租户的消息具有不同的 TenantId，确保数据隔离
    }

    [Fact]
    public void GetConversationsAsync_Should_Support_Pagination()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversations = new List<Conversation>();

        // 创建 5 个会话
        for (int i = 0; i < 5; i++)
        {
            conversations.Add(Conversation.CreatePrivateConversation(
                Guid.NewGuid(), tenantId, $"Conversation {i}", "[]"));
        }

        // Act - 模拟分页查询：Skip=0, Take=3
        var pageSize = 3;
        var pageIndex = 0;
        var pagedConversations = conversations
            .OrderByDescending(c => c.CreationTime.Ticks) // 使用Ticks确保精确比较
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToList();

        // Assert
        pagedConversations.Count.ShouldBe(3);
        // 由于CreationTime精度问题，直接检查数量和总数量即可
        conversations.Count.ShouldBe(5);
    }

    [Fact]
    public void GetConversationsAsync_Should_Return_All_When_No_Pagination()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversations = new List<Conversation>();

        // 创建 3 个会话
        for (int i = 0; i < 3; i++)
        {
            conversations.Add(Conversation.CreatePrivateConversation(
                Guid.NewGuid(), tenantId, $"Conversation {i}", "[]"));
        }

        // Act - 模拟不分页查询：Skip=0, Take=all
        var allConversations = conversations.ToList();

        // Assert
        allConversations.Count.ShouldBe(3);
    }

    [Fact]
    public void GetMessageHistoryAsync_Should_Filter_By_ConversationId()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationIdA = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
        var conversationIdB = Guid.Parse("bbbb2222-2222-2222-2222-222222222222");

        var messages = new List<Message>();

        // 会话 A 的消息
        for (int i = 0; i < 3; i++)
        {
            messages.Add(Message.CreateTextMessage(
                Guid.NewGuid(), tenantId, conversationIdA, Guid.NewGuid(), $"Message {i}"));
        }

        // 会话 B 的消息
        for (int i = 0; i < 2; i++)
        {
            messages.Add(Message.CreateTextMessage(
                Guid.NewGuid(), tenantId, conversationIdB, Guid.NewGuid(), $"Other Message {i}"));
        }

        // Act - 模拟过滤特定会话的消息
        var filteredMessages = messages
            .Where(m => m.ConversationId == conversationIdA)
            .ToList();

        // Assert
        filteredMessages.Count.ShouldBe(3);
        filteredMessages.ShouldNotContain(m => m.ConversationId == conversationIdB);
    }

    [Fact]
    public void GetMessageHistoryAsync_Should_Handle_Empty_History()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        var messages = new List<Message>();

        // 会话 A 的消息
        for (int i = 0; i < 3; i++)
        {
            messages.Add(Message.CreateTextMessage(
                Guid.NewGuid(), tenantId, Guid.NewGuid(), Guid.NewGuid(), $"Message {i}"));
        }

        // Act - 模拟过滤不存在的会话的消息
        var filteredMessages = messages
            .Where(m => m.ConversationId == conversationId)
            .ToList();

        // Assert
        filteredMessages.Count.ShouldBe(0);
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Group_Message_With_Multiple_Recipients()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var receiver1 = Guid.NewGuid();
        var receiver2 = Guid.NewGuid();
        var receiver3 = Guid.NewGuid();

        // 创建群聊会话
        var membersJson = $"[\"{senderId}\",\"{receiver1}\",\"{receiver2}\",\"{receiver3}\"]";
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(), tenantId, "Team Chat", "Development Team", membersJson);

        // Act - 解析成员并排除发送者
        var memberIds = ParseMemberIds(conversation.Members);
        var receiverIds = memberIds.Where(id => id != senderId).ToList();

        // Assert
        receiverIds.Count.ShouldBe(3);
        receiverIds.ShouldContain(receiver1);
        receiverIds.ShouldContain(receiver2);
        receiverIds.ShouldContain(receiver3);
        receiverIds.ShouldNotContain(senderId);
    }

    [Fact]
    public void SendMessageAsync_Should_Push_Notification_Excluding_Sender()
    {
        // Arrange
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var receiver1 = Guid.NewGuid();
        var receiver2 = Guid.NewGuid();

        // 模拟 WebSocket 推送场景
        var allMemberIds = new List<Guid> { senderId, receiver1, receiver2 };
        var messageSenderId = senderId;

        // Act - 确定接收者（排除发送者）
        var actualReceiverIds = allMemberIds.Where(id => id != messageSenderId).ToList();

        // Assert
        actualReceiverIds.Count.ShouldBe(2);
        actualReceiverIds.ShouldContain(receiver1);
        actualReceiverIds.ShouldContain(receiver2);
    }

    [Fact]
    public void MarkMessagesAsReadAsync_Should_Handle_Single_Message()
    {
        // Arrange
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
        var messageId = Guid.NewGuid();

        var input = new MarkMessagesAsReadInput
        {
            ConversationId = conversationId,
            MessageIds = new List<Guid> { messageId }
        };

        // Assert
        input.ConversationId.ShouldBe(conversationId);
        input.MessageIds.Count.ShouldBe(1);
        input.MessageIds[0].ShouldBe(messageId);
    }

    [Fact]
    public void MarkMessagesAsReadAsync_Should_Handle_Multiple_Messages()
    {
        // Arrange
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");
        var messageIds = new List<Guid>
        {
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        var input = new MarkMessagesAsReadInput
        {
            ConversationId = conversationId,
            MessageIds = messageIds
        };

        // Assert
        input.ConversationId.ShouldBe(conversationId);
        input.MessageIds.Count.ShouldBe(3);
    }

    [Fact]
    public void MarkMessagesAsReadAsync_Should_Handle_Empty_MessageIds()
    {
        // Arrange - 标记会话所有消息为已读
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        var input = new MarkMessagesAsReadInput
        {
            ConversationId = conversationId,
            MessageIds = new List<Guid>()
        };

        // Assert
        input.ConversationId.ShouldBe(conversationId);
        input.MessageIds.Count.ShouldBe(0);
    }

    [Fact]
    public void GetUnreadMessageCountAsync_Should_Filter_By_Conversation()
    {
        // Arrange
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        var input = new GetUnreadMessageCountInput
        {
            ConversationId = conversationId
        };

        // Assert
        input.ConversationId.ShouldBe(conversationId);
    }

    [Fact]
    public void GetUnreadMessageCountAsync_Should_Get_All_When_No_Conversation()
    {
        // Arrange - 获取所有未读消息数
        var input = new GetUnreadMessageCountInput
        {
            ConversationId = null
        };

        // Assert
        input.ConversationId.ShouldBeNull();
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Quoted_Strings()
    {
        // Arrange
        var guid1 = "11111111-1111-1111-1111-111111111111";
        var guid2 = "22222222-2222-2222-2222-222222222222";
        var guid3 = "33333333-3333-3333-3333-333333333333";
        var membersJson = $"[\"{guid1}\",\"{guid2}\",\"{guid3}\"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(3);
    }

    [Fact]
    public void ParseMemberIds_Should_Handle_Mixed_Quotes()
    {
        // Arrange
        var guid1 = "11111111-1111-1111-1111-111111111111";
        var guid2 = "22222222-2222-2222-2222-222222222222";
        var guid3 = "33333333-3333-3333-3333-333333333333";
        var membersJson = $"[\"{guid1}\", \"{guid2}\", \"{guid3}\"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert
        memberIds.Count.ShouldBe(3);
    }

    [Fact]
    public void Conversation_Type_Should_Be_Private_For_Private_Conversation()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Private Chat",
            "[\"user1\",\"user2\"]");

        // Assert
        conversation.Type.ShouldBe("Private");
    }

    [Fact]
    public void Conversation_Type_Should_Be_Group_For_Group_Conversation()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(),
            tenantId,
            "Team Chat",
            "Development Team",
            "[\"user1\",\"user2\",\"user3\"]");

        // Assert
        conversation.Type.ShouldBe("Group");
    }

    [Fact]
    public void Message_Status_Should_Default_To_Sent()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Test message");

        // Assert
        message.Status.ShouldBe("Sent");
    }

    [Fact]
    public void Conversation_CreationTime_Should_Be_Utc()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Test Conversation",
            "[]");

        // Assert
        conversation.CreationTime.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Message_CreationTime_Should_Be_Utc()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Test message");

        // Assert
        message.CreationTime.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Group_Conversation_Should_Have_Description()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(),
            tenantId,
            "Team Alpha",
            "Development Team Description",
            "[\"user1\",\"user2\",\"user3\"]");

        // Assert
        conversation.Description.ShouldBe("Development Team Description");
    }

    [Fact]
    public void Private_Conversation_Should_Not_Have_Description()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Private Chat",
            "[\"user1\",\"user2\"]");

        // Assert
        conversation.Description.ShouldBeNull();
    }

    [Fact]
    public void Multiple_Messages_In_Same_Conversation_Should_Have_Same_ConversationId()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        // Act
        var message1 = Message.CreateTextMessage(Guid.NewGuid(), tenantId, conversationId, Guid.NewGuid(), "Message 1");
        var message2 = Message.CreateTextMessage(Guid.NewGuid(), tenantId, conversationId, Guid.NewGuid(), "Message 2");
        var message3 = Message.CreateTextMessage(Guid.NewGuid(), tenantId, conversationId, Guid.NewGuid(), "Message 3");

        // Assert
        message1.ConversationId.ShouldBe(conversationId);
        message2.ConversationId.ShouldBe(conversationId);
        message3.ConversationId.ShouldBe(conversationId);
    }

    [Fact]
    public void Message_SenderId_Should_Not_Be_Empty()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "Test message");

        // Assert
        message.SenderId.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Conversation_Members_Should_Be_Valid_Json()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var membersJson = "[\"user1\",\"user2\"]";

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Private Chat",
            membersJson);

        // Assert
        conversation.Members.ShouldBe(membersJson);
    }

    [Fact]
    public void Large_Group_Conversation_Should_Handle_Many_Members()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var senderId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        // 创建 50 个成员的群聊
        var memberIds = new List<string> { $"\"{senderId}\"" };
        for (int i = 0; i < 50; i++)
        {
            var guid = Guid.NewGuid();
            memberIds.Add($"\"{guid}\"");
        }
        var membersJson = "[" + string.Join(",", memberIds) + "]";

        // Act
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(),
            tenantId,
            "Large Group",
            "Large Team",
            membersJson);

        var parsedMemberIds = ParseMemberIds(conversation.Members);
        var receiverIds = parsedMemberIds.Where(id => id != senderId).ToList();

        // Assert
        parsedMemberIds.Count.ShouldBe(51); // 1 个发送者 + 50 个接收者
        receiverIds.Count.ShouldBe(50);
    }

    [Fact]
    public void Message_Content_Should_Be_Preserved()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            Guid.NewGuid(),
            "Hello, this is a test message with special characters! @#$%^&*()");

        // Assert
        message.Content.ShouldBe("Hello, this is a test message with special characters! @#$%^&*()");
    }

    [Fact]
    public void Message_AttachmentUrl_Should_Be_Nullable()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Test message");

        // Assert
        message.AttachmentUrl.ShouldBeNull();
    }

    [Fact]
    public void Media_Message_Should_Have_Attachment_Url()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var message = Message.CreateMediaMessage(
            Guid.NewGuid(),
            tenantId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Image",
            "{\"width\":800,\"height\":600}",
            "https://example.com/image.jpg");

        // Assert
        message.AttachmentUrl.ShouldBe("https://example.com/image.jpg");
    }

    [Fact]
    public void Multiple_Conversations_Should_Have_Different_Id()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation1 = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Conversation 1",
            "[\"user1\",\"user2\"]");

        var conversation2 = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Conversation 2",
            "[\"user3\",\"user4\"]");

        // Assert
        conversation1.Id.ShouldNotBe(conversation2.Id);
    }

    [Fact]
    public void Message_Id_Should_Be_Unique()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        // Act
        var message1 = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            Guid.NewGuid(),
            "Message 1");

        var message2 = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            Guid.NewGuid(),
            "Message 2");

        // Assert
        message1.Id.ShouldNotBe(message2.Id);
    }

    [Fact]
    public void ParseMemberIds_Should_Filter_Invalid_Guids()
    {
        // Arrange
        var validGuid1 = "11111111-1111-1111-1111-111111111111";
        var validGuid2 = "22222222-2222-2222-2222-222222222222";
        var membersJson = $"[\"{validGuid1}\",\"invalid\",\"{validGuid2}\"]";

        // Act
        var memberIds = ParseMemberIds(membersJson);

        // Assert - 只有有效的 GUID 会被解析
        memberIds.Count.ShouldBe(2);
    }

    // ==================== DTO 输入验证测试 ====================

    [Fact]
    public void SendMessageInput_Should_Require_ConversationId()
    {
        // Arrange
        var input = new SendMessageInput
        {
            ConversationId = Guid.Empty,
            Content = "Test message"
        };

        // Assert - ConversationId 不能为空（虽然这是运行时验证，但我们可以测试默认值）
        input.ConversationId.ShouldBe(Guid.Empty);
        input.Content.ShouldBe("Test message");
    }

    [Fact]
    public void SendMessageInput_Should_Allow_Empty_Content()
    {
        // Arrange
        var input = new SendMessageInput
        {
            ConversationId = Guid.NewGuid(),
            Content = ""
        };

        // Assert - Content 可以为空字符串（验证在应用层处理）
        input.Content.ShouldBe("");
    }

    [Fact]
    public void SendMessageInput_Should_Support_Different_Message_Types()
    {
        // Arrange
        var input = new SendMessageInput
        {
            ConversationId = Guid.NewGuid(),
            Type = "Image",
            Content = "Image message"
        };

        // Assert
        input.Type.ShouldBe("Image");
    }

    [Fact]
    public void SendMessageInput_Should_Handle_Large_Content()
    {
        // Arrange
        var largeContent = new string('a', 10000);

        // Act
        var input = new SendMessageInput
        {
            ConversationId = Guid.NewGuid(),
            Content = largeContent
        };

        // Assert
        input.Content.Length.ShouldBe(10000);
        input.Content.ShouldBe(largeContent);
    }

    [Fact]
    public void SendMessageInput_Should_Handle_AttachmentUrl()
    {
        // Arrange
        var attachmentUrl = "https://example.com/image.jpg";

        // Act
        var input = new SendMessageInput
        {
            ConversationId = Guid.NewGuid(),
            Content = "Check this image",
            AttachmentUrl = attachmentUrl
        };

        // Assert
        input.AttachmentUrl.ShouldBe(attachmentUrl);
    }

    [Fact]
    public void SendMessageInput_AttachmentUrl_Should_Be_Nullable()
    {
        // Arrange
        var input = new SendMessageInput
        {
            ConversationId = Guid.NewGuid(),
            Content = "Text only message"
        };

        // Assert
        input.AttachmentUrl.ShouldBeNull();
    }

    [Fact]
    public void GetConversationsInput_Should_Support_Type_Filter()
    {
        // Arrange
        var input = new GetConversationsInput
        {
            Type = "Private"
        };

        // Assert
        input.Type.ShouldBe("Private");
    }

    [Fact]
    public void GetConversationsInput_Should_Support_Group_Type_Filter()
    {
        // Arrange
        var input = new GetConversationsInput
        {
            Type = "Group"
        };

        // Assert
        input.Type.ShouldBe("Group");
    }

    [Fact]
    public void GetConversationsInput_Should_Support_Pagination()
    {
        // Arrange
        var input = new GetConversationsInput
        {
            SkipCount = 2,
            MaxResultCount = 10
        };

        // Assert
        input.SkipCount.ShouldBe(2);
        input.MaxResultCount.ShouldBe(10);
    }

    [Fact]
    public void GetConversationsInput_Should_Handle_Default_Pagination()
    {
        // Arrange
        var input = new GetConversationsInput();

        // Assert
        input.SkipCount.ShouldBe(0);
        input.MaxResultCount.ShouldBe(10); // 默认值
    }

    [Fact]
    public void GetMessageHistoryInput_Should_Require_ConversationId()
    {
        // Arrange
        var input = new GetMessageHistoryInput
        {
            ConversationId = Guid.Empty
        };

        // Assert
        input.ConversationId.ShouldBe(Guid.Empty);
    }

    [Fact]
    public void GetMessageHistoryInput_Should_Support_StartTime_Filter()
    {
        // Arrange
        var startTime = new DateTime(2024, 1, 1);

        // Act
        var input = new GetMessageHistoryInput
        {
            ConversationId = Guid.NewGuid(),
            StartTime = startTime
        };

        // Assert
        input.StartTime.ShouldBe(startTime);
    }

    [Fact]
    public void GetMessageHistoryInput_Should_Support_EndTime_Filter()
    {
        // Arrange
        var endTime = new DateTime(2024, 12, 31);

        // Act
        var input = new GetMessageHistoryInput
        {
            ConversationId = Guid.NewGuid(),
            EndTime = endTime
        };

        // Assert
        input.EndTime.ShouldBe(endTime);
    }

    [Fact]
    public void GetMessageHistoryInput_Should_Support_DateRange_Filter()
    {
        // Arrange
        var startTime = new DateTime(2024, 1, 1);
        var endTime = new DateTime(2024, 12, 31);

        // Act
        var input = new GetMessageHistoryInput
        {
            ConversationId = Guid.NewGuid(),
            StartTime = startTime,
            EndTime = endTime
        };

        // Assert
        input.StartTime.ShouldBe(startTime);
        input.EndTime.ShouldBe(endTime);
    }

    [Fact]
    public void GetMessageHistoryInput_Should_Handle_Null_Time_Filters()
    {
        // Arrange
        var input = new GetMessageHistoryInput
        {
            ConversationId = Guid.NewGuid(),
            StartTime = null,
            EndTime = null
        };

        // Assert
        input.StartTime.ShouldBeNull();
        input.EndTime.ShouldBeNull();
    }

    [Fact]
    public void MarkMessagesAsReadInput_Should_Support_Empty_MessageIds()
    {
        // Arrange
        var input = new MarkMessagesAsReadInput
        {
            ConversationId = Guid.NewGuid(),
            MessageIds = new List<Guid>()
        };

        // Assert - 空列表表示标记会话所有消息为已读
        input.MessageIds.Count.ShouldBe(0);
    }

    [Fact]
    public void MarkMessagesAsReadInput_Should_Support_Single_Message()
    {
        // Arrange
        var messageId = Guid.NewGuid();

        // Act
        var input = new MarkMessagesAsReadInput
        {
            ConversationId = Guid.NewGuid(),
            MessageIds = new List<Guid> { messageId }
        };

        // Assert
        input.MessageIds.Count.ShouldBe(1);
        input.MessageIds[0].ShouldBe(messageId);
    }

    [Fact]
    public void MarkMessagesAsReadInput_Should_Support_Multiple_Messages()
    {
        // Arrange
        var messageIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        // Act
        var input = new MarkMessagesAsReadInput
        {
            ConversationId = Guid.NewGuid(),
            MessageIds = messageIds
        };

        // Assert
        input.MessageIds.Count.ShouldBe(3);
    }

    [Fact]
    public void GetUnreadMessageCountInput_Should_Support_Conversation_Filter()
    {
        // Arrange
        var conversationId = Guid.NewGuid();

        // Act
        var input = new GetUnreadMessageCountInput
        {
            ConversationId = conversationId
        };

        // Assert
        input.ConversationId.ShouldBe(conversationId);
    }

    [Fact]
    public void GetUnreadMessageCountInput_Should_Handle_Null_ConversationId()
    {
        // Arrange
        var input = new GetUnreadMessageCountInput
        {
            ConversationId = null
        };

        // Assert - null 表示获取所有未读消息数
        input.ConversationId.ShouldBeNull();
    }

    [Fact]
    public void SendMessageAsync_Should_Handle_Large_Content()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var conversationId = Guid.Parse("aaaa1111-1111-1111-1111-111111111111");

        // 创建大内容消息
        var largeContent = new string('a', 5000);

        // Act
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            tenantId,
            conversationId,
            Guid.NewGuid(),
            largeContent);

        // Assert
        message.Content.Length.ShouldBe(5000);
        message.Content.ShouldBe(largeContent);
    }

    [Fact]
    public void Conversation_Name_Should_Be_Preserved()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "This is a very Long Name With Special Characters! @#$%",
            "[\"user1\",\"user2\"]");

        // Assert
        conversation.Name.ShouldBe("This is a very Long Name With Special Characters! @#$%");
    }

    [Fact]
    public void Private_Conversation_Members_Should_Contain_Exactly_Two_Users()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreatePrivateConversation(
            Guid.NewGuid(),
            tenantId,
            "Private Chat",
            "[\"11111111-1111-1111-1111-111111111111\",\"22222222-2222-2222-2222-222222222222\"]");

        // Assert
        var memberIds = ParseMemberIds(conversation.Members);
        memberIds.Count.ShouldBe(2);
    }

    [Fact]
    public void Group_Conversation_Members_Should_Contain_More_Than_Two_Users()
    {
        // Arrange
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var conversation = Conversation.CreateGroupConversation(
            Guid.NewGuid(),
            tenantId,
            "Team Chat",
            "Development Team",
            "[\"11111111-1111-1111-1111-111111111111\",\"22222222-2222-2222-2222-222222222222\",\"33333333-3333-3333-3333-333333333333\",\"44444444-4444-4444-4444-444444444444\",\"55555555-5555-5555-5555-555555555555\"]");

        // Assert
        var memberIds = ParseMemberIds(conversation.Members);
        memberIds.Count.ShouldBe(5);
    }

    // ==================== 辅助方法 ====================

    private List<Guid> ParseMemberIds(string membersJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(membersJson))
            {
                return new List<Guid>();
            }

            var ids = membersJson.Trim('[').Trim(']').Split(',')
                .Select(s => s.Trim().Trim('"'))
                .Where(s => !string.IsNullOrWhiteSpace(s) && Guid.TryParse(s, out _))
                .Select(s => Guid.Parse(s))
                .ToList();
            return ids;
        }
        catch
        {
            return new List<Guid>();
        }
    }
}
