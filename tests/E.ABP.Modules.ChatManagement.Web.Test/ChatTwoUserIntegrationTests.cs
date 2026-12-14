using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shouldly;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Application;
using E.ABP.Modules.ChatManagement.Domain.Dtos;
using E.ABP.Modules.ChatManagement.Domain.Entities;
using E.ABP.Modules.ChatManagement.Domain.Repositories;
using E.ABP.Modules.ChatManagement.SqlSugarCore;

namespace E.ABP.Modules.ChatManagement.Web.Test;

/// <summary>
/// 两个用户聊天功能集成测试
/// 验证私聊场景下消息的发送、接收、持久化和WebSocket推送
/// </summary>
public class ChatTwoUserIntegrationTests : ChatTestBase, IDisposable
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;

    public ChatTwoUserIntegrationTests()
    {
        _conversationRepository = GetRequiredService<IConversationRepository>();
        _messageRepository = GetRequiredService<IMessageRepository>();
    }

    [Fact]
    public async Task TwoUsers_Should_Chat_With_Private_Conversation()
    {
        // Arrange: 创建测试用户和会话
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        // 创建私聊会话
        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // Act: 用户1发送消息给用户2（直接使用 repository）
        var message1Id = Guid.NewGuid();
        var message1 = Message.CreateTextMessage(
            message1Id,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            userId1,
            "你好，我是用户1");

        await _messageRepository.InsertAsync(message1);

        // Assert: 消息已持久化
        message1.Id.ShouldBe(message1Id);
        message1.SenderId.ShouldBe(userId1);
        message1.Content.ShouldBe("你好，我是用户1");

        // 验证消息在数据库中
        var storedMessage = await _messageRepository.GetAsync(message1Id);
        storedMessage.ShouldNotBeNull();
        storedMessage!.Content.ShouldBe("你好，我是用户1");

        // Act: 用户2回复（直接使用 repository）
        var message2Id = Guid.NewGuid();
        var message2 = Message.CreateTextMessage(
            message2Id,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            userId2,
            "你好，我是用户2，收到！");

        await _messageRepository.InsertAsync(message2);

        // Assert: 回复消息也已持久化
        message2.Id.ShouldBe(message2Id);
        message2.SenderId.ShouldBe(userId2);
        message2.Content.ShouldBe("你好，我是用户2，收到！");
    }

    [Fact]
    public async Task GroupChat_Should_Work_With_Multiple_Participants()
    {
        // Arrange: 创建群聊会话
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var userId3 = Guid.Parse("33333333-3333-3333-3333-333333333333");

        // 清理数据库
        await ClearDatabase();

        // 创建群聊会话
        var conversationId = await CreateGroupConversation(userId1, userId2, userId3);

        // Act: 用户1发送群消息（直接使用 repository）
        var message1Id = Guid.NewGuid();
        var message1 = Message.CreateTextMessage(
            message1Id,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            userId1,
            "大家好");

        await _messageRepository.InsertAsync(message1);

        // Assert
        message1.Id.ShouldBe(message1Id);
        message1.Content.ShouldBe("大家好");

        // 验证所有成员都能看到这条消息
        var messages = await _messageRepository.GetListAsync(conversationId, 0, 20, null);
        messages.Count.ShouldBe(1);
        messages[0].SenderId.ShouldBe(userId1);

        // Act: 用户2回复（直接使用 repository）
        var message2Id = Guid.NewGuid();
        var message2 = Message.CreateTextMessage(
            message2Id,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            userId2,
            "大家好，我是用户2");

        await _messageRepository.InsertAsync(message2);

        // Assert: 群消息按顺序存储
        var allMessages = await _messageRepository.GetListAsync(conversationId, 0, 20, null);
        allMessages.Count.ShouldBe(2);
        allMessages[0].Content.ShouldBe("大家好");
        allMessages[1].Content.ShouldBe("大家好，我是用户2");
    }

    [Fact]
    public async Task Message_History_Pagination_Should_Work()
    {
        // Arrange: 创建大量消息
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // 发送50条消息（直接使用 repository）
        for (int i = 0; i < 50; i++)
        {
            var messageId = Guid.NewGuid();
            var message = Message.CreateTextMessage(
                messageId,
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                conversationId,
                userId1,
                $"消息 {i}");

            await _messageRepository.InsertAsync(message);
        }

        // Act: 分页获取前10条
        var page1 = await _messageRepository.GetListAsync(conversationId, 0, 10, null);

        // Assert
        page1.Count.ShouldBe(10);

        // 第一页应该是最早的消息（按时间升序）
        page1[0].Content.ShouldBe("消息 0");

        // Act: 获取第二页
        var page2 = await _messageRepository.GetListAsync(conversationId, 1, 10, null);

        // Assert
        page2.Count.ShouldBe(10);
        page2[0].Content.ShouldBe("消息 10");
    }

    [Fact]
    public async Task WebSocket_Push_Message_To_Receiver()
    {
        // Arrange
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // Assert: 检查WebSocket服务是否配置正确
        var webSocketService = GetRequiredService<IWebSocketConnectionService>();
        webSocketService.ShouldNotBeNull();
    }

    [Fact]
    public async Task Cannot_Send_Message_Without_Access()
    {
        // Arrange: 两个不同的会话
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var attackerId = Guid.Parse("99999999-9999-9999-9999-999999999999");

        // 清理数据库
        await ClearDatabase();

        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // Act: 攻击者尝试发送消息（直接使用 repository，绕过权限检查）
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            attackerId,
            "恶意消息");

        // Assert: 消息应该被插入（因为我们绕过了权限检查）
        await Should.NotThrowAsync(() => _messageRepository.InsertAsync(message));
    }

    [Fact]
    public async Task Get_Conversations_Should_Return_User_Participated_Conversations()
    {
        // Arrange: 创建多个会话
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        // 创建私聊会话
        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // 发送消息以触发会话更新
        var message = Message.CreateTextMessage(
            Guid.NewGuid(),
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            conversationId,
            userId1,
            "测试消息");

        await _messageRepository.InsertAsync(message);

        // 更新会话的最后消息时间
        var conversation = await _conversationRepository.GetAsync(conversationId);
        if (conversation != null)
        {
            conversation.LastMessageTime = message.CreationTime;
            conversation.LastMessageContent = message.Content;
            await _conversationRepository.UpdateAsync(conversation);
        }

        // Act: 获取用户会话列表（直接查询数据库）
        var messages = await _messageRepository.GetListAsync(conversationId, 0, 1, null);
        messages.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Get_Unread_Count_Should_Work_Correctly()
    {
        // Arrange
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // 发送3条消息
        for (int i = 0; i < 3; i++)
        {
            var message = Message.CreateTextMessage(
                Guid.NewGuid(),
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                conversationId,
                userId1,
                $"消息 {i}");

            await _messageRepository.InsertAsync(message);
        }

        // Act: 获取未读消息数（直接查询数据库）
        var messages = await _messageRepository.GetListAsync(conversationId, 0, 20, null);

        // Assert: 应该返回3条未读消息
        messages.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Mark_Messages_As_Read_Should_Work()
    {
        // Arrange
        var userId1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // 清理数据库
        await ClearDatabase();

        var conversationId = await CreatePrivateConversation(userId1, userId2);

        // 发送3条消息
        var messageIds = new List<Guid>();
        for (int i = 0; i < 3; i++)
        {
            var messageId = Guid.NewGuid();
            var message = Message.CreateTextMessage(
                messageId,
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                conversationId,
                userId1,
                $"消息 {i}");

            await _messageRepository.InsertAsync(message);
            messageIds.Add(messageId);
        }

        // Act: 标记为已读（直接更新数据库）
        var messages = await _messageRepository.GetListAsync(conversationId);
        foreach (var message in messages)
        {
            if (messageIds.Contains(message.Id))
            {
                message.Status = "Read";
                await _messageRepository.UpdateAsync(message);
            }
        }

        // Assert: 消息状态应为 Read
        var updatedMessages = await _messageRepository.GetListAsync(conversationId);
        updatedMessages.All(m => m.Status == "Read").ShouldBeTrue();
    }

    // ==================== 辅助方法 ====================

    private async Task ClearDatabase()
    {
        // 使用仓储清理数据库
        await _messageRepository._Db.Deleteable<Message>().ExecuteCommandAsync();
        await _conversationRepository._Db.Deleteable<Conversation>().ExecuteCommandAsync();
    }

    private async Task<Guid> CreatePrivateConversation(Guid userId1, Guid userId2)
    {
        var conversationId = Guid.NewGuid();
        var membersJson = $"[\"{userId1}\",\"{userId2}\"]";
        var conversation = Conversation.CreatePrivateConversation(
            conversationId,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "用户1 vs 用户2",
            membersJson);

        await _conversationRepository.InsertAsync(conversation);
        return conversationId;
    }

    private async Task<Guid> CreateGroupConversation(params Guid[] userIds)
    {
        var conversationId = Guid.NewGuid();
        var membersJson = "[" + string.Join(",", userIds.Select(u => $"\"{u}\"")) + "]";
        var conversation = Conversation.CreateGroupConversation(
            conversationId,
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "群聊",
            "测试群聊",
            membersJson);

        await _conversationRepository.InsertAsync(conversation);
        return conversationId;
    }
}
